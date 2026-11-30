using System;
using System.Collections.Generic;
using Hung.Base;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Video;


[CreateAssetMenu(fileName = "Tutorial", menuName = "ScriptableObjects/Tutorial")]
public class TutorialDataSO : ScriptableObject
{
    [Serializable]
    public class ActionData
    {
        public string Name;
        public float Delay = 0;
        public List<string> PostProcessActions = new List<string>();
        public TUTORIAL_ACTION Type;
        public HAND_ACTION Action;
        public Ease Ease;
        public string Description;
        public Vector2 Padding;
        public Vector2 Offset;
        [SerializeField] private ItemId contentItemId;
        public ItemId ContentItemId
        {
            get
            {
                return contentItemId;
            }
        }
        public string ContentString;
        public List<string> Conditions;
        public List<int> AdvanceSteps;
        [HideInInspector]
        public Vector3 Pos1;
        [HideInInspector]
        public Vector3 Pos2;
        [HideInInspector]
        public Transform CallOutRectTf;
        [HideInInspector]
        public Image CallOutFrame;
        [HideInInspector]
        public bool IsUI = true;
        public List<string> OtherActions = new List<string>();

    }
    [Serializable]
    public class LoadingData
    {
        public TUTORIAL_LOADING Type;
        public VideoClip Video;
        public string VideoName;
    }
    [Serializable]
    public class ConditionAction
    {
        public string Condition;
        public ActionData Action;
    }

    [Serializable]
    public class TutorialData
    {
        
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("LoadingDatas")]
        private SerializedDictionary<int, List<LoadingData>> loadingDatas = new();
        public Dictionary<int, List<LoadingData>> LoadingDatas
        {
            get => loadingDatas.Value;
            set => loadingDatas.Value = value;
        }
        public List<ConditionAction> ConditionActions;
    }
    [Serializable]
    public class IndexData<T>
    {
        public int Index;
        public List<T> Value;
    }

    [SerializeField]
    protected SerializedDictionary<int, TutorialData> tutorialDatas = new();
    public Dictionary<int, TutorialData> TutorialDatas => tutorialDatas.Value;
    [SerializeField]
    protected SerializedDictionary<int, List<IndexData<Vector2Int>>> exceptPositions = new();
    public Dictionary<int, List<IndexData<Vector2Int>>> ExceptPositions => exceptPositions.Value;
    [SerializeField]
    protected SerializedDictionary<int, List<IndexData<GameObject>>> tutorialPets = new();
    public Dictionary<int, List<IndexData<GameObject>>> TutorialPets => tutorialPets.Value;
}

