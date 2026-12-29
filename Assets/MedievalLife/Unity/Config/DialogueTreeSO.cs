using System.Collections.Generic;
using MedievalLife.Core.NPC;
using UnityEngine;

namespace MedievalLife.Unity.Config
{
    [CreateAssetMenu(fileName = "DialogueTree", menuName = "Medieval Life/NPC/Pohon Dialog")]
    public sealed class DialogueTreeSO : ScriptableObject
    {
        public string DialogueId;
        public string StartNodeId = "n_start";
        public List<DialogueNode> Nodes = new List<DialogueNode>();

        public DialogueTree ToCoreTree()
        {
            return new DialogueTree
            {
                DialogueId = DialogueId,
                StartNodeId = StartNodeId,
                Nodes = new List<DialogueNode>(Nodes)
            };
        }
    }
}
