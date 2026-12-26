using Hazel;
using UnityEngine;

namespace TONE.Modules.Rpc
{
    class RpcFlashColor : BaseModdedRpc
    {
        public override byte RpcType => (byte)CustomRPC.FlashColor;
        public RpcFlashColor(uint netId, Color color, float duration) : base(netId)
        {
            this.color = color;
            this.duration = duration;
        }

        public override void SerializeRpcValues(MessageWriter msg)
        {
            msg.Write(color);
            msg.Write(duration);
        }

        private readonly Color color;
        private readonly float duration;
    }
}