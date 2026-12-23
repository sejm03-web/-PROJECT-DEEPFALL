using System.Collections.Generic;
using System.IO;
using Deepfall.Traps;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Traps in co-op (0.8.4): a plate stepped on, a floor giving way, a grate or a portcullis, in one player's game
    /// happens in everyone's. Every game builds the same rooms in the same order, so a number says which.
    /// </summary>
    public sealed class CoopTraps : MonoBehaviour
    {
        private const byte PlateKind = 0;
        private const byte ContraptionKind = 1;

        private readonly List<PressurePlate> _plates = new List<PressurePlate>();
        private readonly List<Contraption> _contraptions = new List<Contraption>();

        public IReadOnlyList<PressurePlate> Plates => _plates;
        public IReadOnlyList<Contraption> Contraptions => _contraptions;

        public static CoopTraps Share(GameObject runner, Transform root)
        {
            CoopTraps traps = runner.AddComponent<CoopTraps>();
            traps.Watch(root);
            return traps;
        }

        /// <summary>Shares the traps under this too. Every player must add the same things in the same order.</summary>
        public void Watch(Transform root)
        {
            _plates.AddRange(root.GetComponentsInChildren<PressurePlate>(true));
            _contraptions.AddRange(root.GetComponentsInChildren<Contraption>(true));
        }

        public void Release() => Destroy(this);

        private void OnEnable()
        {
            CoopHooks.PlatePressed += OnPlate;
            CoopHooks.ContraptionSprung += OnContraption;
            CoopLink.On(CoopMessage.Trap, OnTrap);
        }

        private void OnDisable()
        {
            CoopHooks.PlatePressed -= OnPlate;
            CoopHooks.ContraptionSprung -= OnContraption;
            CoopLink.Off(CoopMessage.Trap, OnTrap);
        }

        private void OnPlate(PressurePlate plate) => Send(PlateKind, _plates.IndexOf(plate));

        private void OnContraption(Contraption thing) => Send(ContraptionKind, _contraptions.IndexOf(thing));

        private static void Send(byte kind, int index)
        {
            if (index >= 0 && CoopSession.Active)
            {
                CoopLink.Send(CoopMessage.Trap, Pack(kind, index));
            }
        }

        public static byte[] Pack(byte kind, int index) => CoopCodec.Write(writer =>
        {
            writer.Write(kind);
            writer.Write((ushort)index);
        });

        private void OnTrap(ulong sender, byte[] data)
        {
            if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Trap, data, except: sender);
            }

            using BinaryReader reader = CoopCodec.Read(data);
            byte kind = reader.ReadByte();
            int index = reader.ReadUInt16();
            if (kind == PlateKind && index < _plates.Count && _plates[index] != null)
            {
                _plates[index].PressAsOthersDid();
            }
            else if (kind == ContraptionKind && index < _contraptions.Count && _contraptions[index] != null)
            {
                _contraptions[index].SpringAsOthersDid();
            }
        }
    }
}
