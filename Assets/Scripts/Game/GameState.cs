namespace MergeDrop
{
    public enum GameState
    {
        /// <summary>시작하기 전, 꺼진 초에 불을 붙이는 동안.</summary>
        Intro,
        Playing,
        /// <summary>여의주가 완성되어, 제한 시간 안에 퇴마 주문을 채우는 마지막 장면.</summary>
        Rite,
        Cleared,
        GameOver,
    }
}
