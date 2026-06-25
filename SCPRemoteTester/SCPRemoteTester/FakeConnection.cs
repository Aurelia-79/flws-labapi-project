using System;
using Mirror;

namespace SCPRemoteTester
{
    public sealed class FakeConnection(int id) : NetworkConnectionToClient(id)
    {
        public override string address => "localhost";

        public override void Send(ArraySegment<byte> segment, int channelId = 0)
        {
            // 假人不需要实际网络传输，吞掉所有发送
        }
    }
}

