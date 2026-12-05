using System.Globalization;

namespace SpatialStudyRoom.Core
{
    public enum StudyLanguage { Chinese, English }

    public static class StudyText
    {
        public static readonly string[] TasksZh = { "确定本次目标", "复习学习卡片", "完成一次专注", "记录学习收获" };
        public static readonly string[] TasksEn = { "Set a study goal", "Review flashcards", "Complete a focus", "Reflect on learning" };
        public static readonly string[] FrontZh = { "光合作用", "主动回忆", "间隔复习", "勾股定理", "机会成本", "检验假设" };
        public static readonly string[] FrontEn = { "Photosynthesis", "Active recall", "Spaced review", "Pythagoras", "Opportunity cost", "Test a hypothesis" };
        public static readonly string[] BackZh = { "用光能制造有机物", "不看答案提取记忆", "逐渐拉长复习间隔", "直角边平方和等于斜边平方", "放弃的最佳替代方案的价值", "用证据检验可反驳的预测" };
        public static readonly string[] BackEn = { "Light becomes chemical energy", "Recall before looking", "Increase time between reviews", "a² + b² = c² in a right triangle", "Value of the best forgone option", "Test a falsifiable prediction" };

        public static string Pick(StudyLanguage language, string chinese, string english) =>
            language == StudyLanguage.Chinese ? chinese : english;

        public static string Clock(int seconds) => string.Format(CultureInfo.InvariantCulture,
            "{0:00}:{1:00}", seconds / 60, seconds % 60);
    }
}
