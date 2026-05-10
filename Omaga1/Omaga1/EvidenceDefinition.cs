namespace Omaga1
{
    public sealed class EvidenceDefinition
    {
        public EvidenceDefinition(int id, string text)
        {
            Id = id;
            Text = text;
        }

        public int Id { get; private set; }

        public string Text { get; private set; }
    }

    public sealed class RoundEvidence
    {
        public RoundEvidence(int roundId, string text, bool isFake, ushort pickupSerial)
        {
            RoundId = roundId;
            Text = text;
            IsFake = isFake;
            PickupSerial = pickupSerial;
        }

        public int RoundId { get; private set; }

        public string Text { get; private set; }

        public bool IsFake { get; private set; }

        public ushort PickupSerial { get; private set; }
    }
}
