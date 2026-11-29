using AmongUs.InnerNet.GameDataMessages;
using Hazel;
using UnityEngine;

namespace TONE.Modules.Rpc
{
    class RpcTeleport : CustomModdedData
    {
        public override GameDataTypes FirstDataType => GameDataTypes.RpcFlag;

        public RpcTeleport(uint netId, Vector2 position, ushort newSid) : base()
        {
            this.netId = netId;
            this.position = position;
            this.newSid = newSid;
        }

        public override void SerializeCustomValues(MessageWriter msg)
        {
            msg.WritePacked(netId);
            msg.Write((byte)RpcCalls.SnapTo);
            NetHelpers.WriteVector2(position, msg);
            msg.Write(newSid);
        }

        private readonly uint netId;
        private readonly Vector2 position;
        private readonly ushort newSid;
    }
}