namespace Souls.Core
{
    /// <summary>
    /// Layer indices must stay in sync with ProjectSettings/TagManager.asset.
    /// Hit detection uses explicit masks, so the collision matrix is only a perf concern.
    /// </summary>
    public static class GameLayers
    {
        public const int Default = 0;
        public const int TransparentFX = 1;
        public const int IgnoreRaycast = 2;
        public const int Water = 4;
        public const int UI = 5;
        public const int Player = 6;
        public const int Enemy = 7;
        public const int Hurtbox = 8;
        public const int Hitbox = 9;
        public const int Ground = 10;
        public const int Interactable = 11;
        public const int CameraBlock = 12;
        public const int Projectile = 13;

        public static int Mask(params int[] layers)
        {
            int mask = 0;
            for (int i = 0; i < layers.Length; i++)
            {
                mask |= 1 << layers[i];
            }
            return mask;
        }

        public static string Name(int layer) => UnityEngine.LayerMask.LayerToName(layer);
    }
}
