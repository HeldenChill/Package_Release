#if UNITY_EDITOR || HUNG_AGENT_LINK
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Hung.AutoTest.Link
{
    /// <summary>
    /// Loopback socket for the agent link: one JSON line in, one JSON line out. Threads only wait and pass messages;
    /// requests run where <see cref="TryTake"/> and <see cref="Complete"/> are called. Uses no Unity API except JsonUtility,
    /// so it keeps answering while Unity is paused behind an ad.
    /// </summary>
    public sealed class AgentLinkServer : IDisposable
    {
        private readonly TcpListener listener;
        private readonly object gate = new object();
        private readonly List<TcpClient> clients = new List<TcpClient>();
        private AgentLinkRequest queued;
        private string runningId;
        private AgentLinkResponse finished;
        private bool paused;
        private bool disposed;

        /// <param name="port">0 picks any free port.</param>
        public AgentLinkServer(int port)
        {
            listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            LocalEndPoint = (IPEndPoint)listener.LocalEndpoint;
            StartThread(AcceptLoop, "AgentLink accept");
        }

        public int Port => LocalEndPoint.Port;
        internal IPEndPoint LocalEndPoint { get; }

        /// <summary>Set when the app goes to the background; waiting clients are told at once.</summary>
        public bool Paused
        {
            get { lock (gate) return paused; }
            set { lock (gate) { paused = value; Monitor.PulseAll(gate); } }
        }

        /// <summary>Presses Back in this app; runs on a link thread, so it works while an ad covers the game. Null: not supported.</summary>
        public Action BackKey { get; set; }

        public bool TryTake(out AgentLinkRequest request)
        {
            lock (gate)
            {
                request = queued;
                queued = null;
                return request != null;
            }
        }

        public void Complete(AgentLinkResponse response)
        {
            lock (gate)
            {
                if (response == null || response.id != runningId) return;
                finished = response;
                runningId = null;
                Monitor.PulseAll(gate);
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                foreach (TcpClient client in clients) client.Close();
                clients.Clear();
                Monitor.PulseAll(gate);
            }
            listener.Stop();
        }

        private static void StartThread(ThreadStart body, string name) =>
            new Thread(body) { IsBackground = true, Name = name }.Start();

        private void AcceptLoop()
        {
            while (true)
            {
                TcpClient client;
                try { client = listener.AcceptTcpClient(); }
                catch (SocketException) { return; }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; }

                lock (gate)
                {
                    if (disposed) { client.Close(); return; }
                    clients.Add(client);
                }
                StartThread(() => Serve(client), "AgentLink client");
            }
        }

        private void Serve(TcpClient client)
        {
            try
            {
                var utf8 = new UTF8Encoding(false);
                using var reader = new StreamReader(client.GetStream(), utf8);
                using var writer = new StreamWriter(client.GetStream(), utf8) { AutoFlush = true, NewLine = "\n" };
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length == 0) continue;
                    AgentLinkResponse response = Handle(line);
                    if (response == null) return;
                    writer.WriteLine(JsonUtility.ToJson(response));
                }
            }
            catch (IOException) { }               // the PC went away
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            finally
            {
                lock (gate) clients.Remove(client);
                client.Close();
            }
        }

        private AgentLinkResponse Handle(string line)
        {
            AgentLinkRequest request;
            try { request = JsonUtility.FromJson<AgentLinkRequest>(line); }
            catch (ArgumentException e) { return AgentLinkResponse.Create("", AgentLinkStatus.Error, "Bad JSON: " + e.Message); }
            if (request == null || string.IsNullOrEmpty(request.id) || string.IsNullOrEmpty(request.cmd))
                return AgentLinkResponse.Create(request?.id ?? "", AgentLinkStatus.Error, "A request needs id and cmd.");

            if (request.cmd == "back")
            {
                if (BackKey == null) return AgentLinkResponse.Create(request.id, AgentLinkStatus.Error, "This device has no Back key.");
                try { BackKey(); return AgentLinkResponse.Create(request.id, AgentLinkStatus.Passed, ""); }
                catch (Exception e) { return AgentLinkResponse.Create(request.id, AgentLinkStatus.Error, e.Message); }
            }

            lock (gate)
            {
                if (request.cmd == "ping")
                    return AgentLinkResponse.Create(request.id, AgentLinkStatus.Passed, "", paused ? "{\"paused\":true}" : "{\"paused\":false}");
                if (request.cmd != "wait")
                {
                    if (runningId != null)
                        return AgentLinkResponse.Create(request.id, AgentLinkStatus.Error, $"busy with request {runningId}");
                    runningId = request.id;
                    finished = null;
                    queued = request;
                }

                while (!disposed)
                {
                    if (finished != null && finished.id == request.id) return finished;
                    if (runningId != request.id)
                        return AgentLinkResponse.Create(request.id, AgentLinkStatus.Error, "No such request.");
                    if (paused) return AgentLinkResponse.Create(request.id, AgentLinkStatus.Paused, "The app is in the background.");
                    Monitor.Wait(gate);
                }
                return null;
            }
        }
    }
}
#endif
