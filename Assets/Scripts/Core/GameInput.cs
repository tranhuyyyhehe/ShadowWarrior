using UnityEngine;

namespace ShadowWarrior
{
    /// <summary>Nguồn điều khiển thay cho bàn phím / chuột (bot chơi thử, replay, tay cầm sau này).</summary>
    public interface IInputSource
    {
        bool Left { get; }
        bool Right { get; }
        bool Down { get; }
        bool Block { get; }
        bool AttackDown { get; }    // chỉ true đúng khung hình vừa bấm
        bool SpellDown(int slot);   // slot 0..3
    }

    /// <summary>
    /// Một chỗ duy nhất đọc phím điều khiển trận đấu: A/D hoặc mũi tên = đi, S/↓ = ngồi (bỏ nhảy, Space / W / ↑ không còn dùng),
    /// chuột trái/J = đánh, chuột phải/K = đỡ, 1-4 = phép. Gán Override để thay bằng nguồn khác.
    /// </summary>
    public static class GameInput
    {
        public static IInputSource Override;

        static readonly KeyCode[] SpellKeys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };

        public static bool Left { get { return Override != null ? Override.Left : (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)); } }
        public static bool Right { get { return Override != null ? Override.Right : (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)); } }
        public static bool Down { get { return Override != null ? Override.Down : (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)); } }
        public static bool Block { get { return Override != null ? Override.Block : (Input.GetMouseButton(1) || Input.GetKey(KeyCode.K)); } }
        public static bool AttackDown { get { return Override != null ? Override.AttackDown : (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J)); } }

        public static bool SpellDown(int slot)
        {
            if (slot < 0 || slot >= SpellKeys.Length) return false;
            return Override != null ? Override.SpellDown(slot) : Input.GetKeyDown(SpellKeys[slot]);
        }
    }
}
