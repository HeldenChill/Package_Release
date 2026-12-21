using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Jobs;
using UnityEngine;

namespace Hung.Diagnostics.Tests
{
    public class GameLogInJobTests
    {
        private struct LogJob : IJob
        {
            public void Execute() => GameLog.Info("Test", "InJob");
        }

        [Test]
        public void Info_InsideJobOnMainThread_WritesEntryWithoutUnityTime()
        {
            GameLog.Shutdown();
            var config = ScriptableObject.CreateInstance<GameLogConfig>();
            string path = null;
            try
            {
                GameLog.Initialize(config);
                path = GameLog.CurrentLogFilePath;
                new LogJob().Run();
                GameLog.Info("Test", "Outside");
                GameLog.Shutdown();

                string[] lines = File.ReadAllLines(path);
                StringAssert.Contains("\"frame\":-1", lines.Single(l => l.Contains("\"InJob\"")));
                StringAssert.DoesNotContain("\"frame\":-1", lines.Single(l => l.Contains("\"Outside\"")));
            }
            finally
            {
                GameLog.Shutdown();
                if (path != null) File.Delete(path);
                Object.DestroyImmediate(config);
            }
        }
    }
}
