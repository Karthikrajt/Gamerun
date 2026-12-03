using System;

namespace WildRun.Logic
{
    /// <summary>Axis-aligned box in world metres (x right, y up, z forward).</summary>
    public struct Box
    {
        public float CenterX, CenterY, CenterZ;
        public float SizeX, SizeY, SizeZ;

        public Box(float cx, float cy, float cz, float sx, float sy, float sz)
        {
            CenterX = cx; CenterY = cy; CenterZ = cz;
            SizeX = sx; SizeY = sy; SizeZ = sz;
        }

        public float MinX => CenterX - SizeX * 0.5f;
        public float MaxX => CenterX + SizeX * 0.5f;
        public float MinY => CenterY - SizeY * 0.5f;
        public float MaxY => CenterY + SizeY * 0.5f;
        public float MinZ => CenterZ - SizeZ * 0.5f;
        public float MaxZ => CenterZ + SizeZ * 0.5f;

        public Box Translated(float x, float y, float z)
        {
            return new Box(CenterX + x, CenterY + y, CenterZ + z, SizeX, SizeY, SizeZ);
        }

        public bool Overlaps(Box other)
        {
            return MinX < other.MaxX && MaxX > other.MinX
                && MinY < other.MaxY && MaxY > other.MinY
                && MinZ < other.MaxZ && MaxZ > other.MinZ;
        }
    }

    [Serializable]
    public class CollisionSettings
    {
        public float hitboxHalfWidth = 0.42f;
        public float standingHeight = 1.4f;
        public float slidingHeight = 0.65f;

        /// <summary>Gap between the ground and the bottom of the hitbox (paws can brush low debris).</summary>
        public float footClearance = 0.15f;

        public float hitboxBack = 0.7f;
        public float hitboxFront = 0.9f;

        /// <summary>Side bumps forgiven inside the stumble window; the next one ends the run.</summary>
        public int forgivenStumbles = 1;

        public float stumbleWindow = 6f;
        public float crashToGameOverDelay = 1.1f;

        /// <summary>
        /// The runner's hitbox swept from its previous to its current position along the track, so fast movement
        /// cannot skip over thin obstacles between frames.
        /// </summary>
        public Box SweptHitbox(float x, float y, float z, float previousZ, bool sliding)
        {
            float height = sliding ? slidingHeight : standingHeight;
            float back = Math.Min(previousZ, z) - hitboxBack;
            float front = z + hitboxFront;
            return new Box(x, y + footClearance + height * 0.5f, (back + front) * 0.5f, hitboxHalfWidth * 2f, height, front - back);
        }
    }

    /// <summary>
    /// Obstacle hitboxes relative to the obstacle's anchor (lane centre, ground level, row Z). Single source of truth
    /// for both the Unity colliders and the fairness simulation tests.
    /// </summary>
    public static class ObstacleGeometry
    {
        /// <summary>Top of every jumpable obstacle.</summary>
        public const float JumpObstacleTop = 1.0f;

        /// <summary>Lowest point of hanging vines; standing runners hit them, sliding runners pass under.</summary>
        public const float VinesBottom = 1.15f;

        /// <summary>Top of pits and broken bridges: a grounded runner's hitbox reaches into them.</summary>
        public const float HoleTop = 0.2f;

        public static float PathHalfWidth(float laneWidth)
        {
            return laneWidth * LaneMath.LaneCount * 0.5f + 0.4f;
        }

        public static Box LocalHitbox(ObstacleKind kind, float laneWidth)
        {
            float pathWidth = PathHalfWidth(laneWidth) * 2f;
            switch (kind)
            {
                case ObstacleKind.Rock: return new Box(0f, 1.2f, 0f, 2.0f, 2.4f, 1.8f);
                case ObstacleKind.WoodenBarrier: return new Box(0f, JumpObstacleTop * 0.5f, 0f, 2.2f, JumpObstacleTop, 0.5f);
                case ObstacleKind.Fire: return new Box(0f, JumpObstacleTop * 0.5f, 0f, 2.0f, JumpObstacleTop, 1.2f);
                case ObstacleKind.Pit: return new Box(0f, HoleTop * 0.5f - 0.1f, 0f, 2.3f, HoleTop + 0.2f, 2.3f);
                case ObstacleKind.HangingVines: return new Box(0f, VinesBottom + 1.15f, 0f, 2.4f, 2.3f, 0.6f);
                case ObstacleKind.FallenTree: return new Box(0f, JumpObstacleTop * 0.5f, 0f, pathWidth, JumpObstacleTop, 1.0f);
                case ObstacleKind.BrokenBridge: return new Box(0f, HoleTop * 0.5f - 0.1f, 0f, pathWidth, HoleTop + 0.2f, 3.0f);
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>World-space hitbox of an obstacle placed in <paramref name="lane"/> of a row at <paramref name="rowZ"/>.</summary>
        public static Box WorldHitbox(ObstacleKind kind, int lane, float rowZ, float laneWidth)
        {
            float x = ObstacleRules.IsFullWidth(kind) ? 0f : LaneMath.LaneToX(lane, laneWidth);
            return LocalHitbox(kind, laneWidth).Translated(x, 0f, rowZ);
        }
    }
}
