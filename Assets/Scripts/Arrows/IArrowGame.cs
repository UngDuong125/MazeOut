namespace MazeOut
{
    /// <summary>
    /// Phần logic game. View chỉ báo "bị tap", game quyết định rồi gọi lại
    /// arrow.PlayExit(...) hoặc arrow.PlayBlocked().
    /// </summary>
    public interface IArrowGame
    {
        void TryMove(ArrowView arrow);
    }
}
