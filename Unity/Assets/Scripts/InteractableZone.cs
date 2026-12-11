using UnityEngine;

namespace GodOfPickaxe
{
    public enum ZoneType
    {
        Shop,
        Blacksmith,
        DungeonPortal,
        QuestNpc
    }

    public class InteractableZone : MonoBehaviour
    {
        [SerializeField] private ZoneType _zoneType = ZoneType.Blacksmith;
        [SerializeField] private string _speakerName = "대장장이";
        [SerializeField] private string _dialogueText = "어서 오게! 마음에 드는 무기를 골라 보게나!";
        [SerializeField] private string _promptMessage = "[F] 대장장이 대화 / 무기 상점";
        [SerializeField] private Sprite _dialoguePortrait;

        public ZoneType Type => _zoneType;
        public string SpeakerName => _speakerName;
        public string DialogueText => _dialogueText;
        public string PromptMessage => _promptMessage;
        public Sprite DialoguePortrait => _dialoguePortrait;

        public void Configure(ZoneType zoneType, string speakerName, string dialogueText, string promptMessage, Sprite dialoguePortrait = null)
        {
            _zoneType = zoneType;
            _speakerName = speakerName;
            _dialogueText = dialogueText;
            _promptMessage = promptMessage;
            _dialoguePortrait = dialoguePortrait;
        }
    }
}
