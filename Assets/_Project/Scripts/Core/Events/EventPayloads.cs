using UnityEngine;

namespace MidnightProtocol.Events
{
    public enum ItemType
    {
        RegularGoods,
        MeatTray
    }

    public enum SpillType
    {
        Dirt,
        Blood
    }

    public enum MopType
    {
        StandardMop,
        RedMop
    }

    public enum RoomId
    {
        SalesFloor,
        Storage
    }

    public readonly struct CheckoutScanPayload
    {
        public ItemType ItemType { get; }
        public int RemainingOnBelt { get; }

        public CheckoutScanPayload(ItemType itemType, int remainingOnBelt)
        {
            ItemType = itemType;
            RemainingOnBelt = remainingOnBelt;
        }
    }

    public readonly struct SpillCleanPayload
    {
        public SpillType SpillType { get; }
        public MopType MopType { get; }
        public Vector3 WorldPosition { get; }

        public SpillCleanPayload(SpillType spillType, MopType mopType, Vector3 worldPosition = default)
        {
            SpillType = spillType;
            MopType = mopType;
            WorldPosition = worldPosition;
        }
    }

    public readonly struct ShelfStockPayload
    {
        public ItemType ItemType { get; }
        public int ActiveCustomersInHall { get; }
        public Vector3 WorldPosition { get; }

        public ShelfStockPayload(ItemType itemType, int activeCustomersInHall, Vector3 worldPosition = default)
        {
            ItemType = itemType;
            ActiveCustomersInHall = activeCustomersInHall;
            WorldPosition = worldPosition;
        }
    }

    public readonly struct RoomLightPayload
    {
        public RoomId RoomId { get; }
        public bool IsOn { get; }

        public RoomLightPayload(RoomId roomId, bool isOn)
        {
            RoomId = roomId;
            IsOn = isOn;
        }
    }

    public readonly struct RuleViolationPayload
    {
        public string RuleId { get; }
        public int SeverityDelta { get; }
        public Vector3 WorldPos { get; }

        public RuleViolationPayload(string ruleId, int severityDelta, Vector3 worldPos)
        {
            RuleId = ruleId;
            SeverityDelta = severityDelta;
            WorldPos = worldPos;
        }
    }

    public readonly struct SubtitlePayload
    {
        public string Text { get; }
        public float Duration { get; }

        public SubtitlePayload(string text, float duration)
        {
            Text = text;
            Duration = duration;
        }
    }
}
