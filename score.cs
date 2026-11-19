namespace Pos
{
    public interface IRounding
    {
        decimal Round(decimal value);
    }

    public sealed class DecimalRounding : IRounding
    {
        public decimal Round(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }

    public sealed class IntegerRounding : IRounding
    {
        public decimal Round(decimal value)
        {
            return Math.Round(value, 0, MidpointRounding.AwayFromZero);
        }
    }

    public sealed class ScoreCalculator
    {
        private readonly IRounding rounding;

        public ScoreCalculator(IRounding rounding)
        {
            this.rounding = rounding;
        }

        public decimal Calculate(Course course, Guid studentId)
        {
            IReadOnlyList<Evaluation> evaluations = course.GetEvaluations(studentId);
            IReadOnlyList<Criterion> criteria = course.GetCriteria();
            decimal totalWeight = 0;
            foreach (Criterion criterion in criteria)
            {
                totalWeight += criterion.Weight;
            }

            decimal result = 0;
            foreach (Criterion criterion in criteria)
            {
                foreach (Evaluation evaluation in evaluations)
                {
                    if (evaluation.CriterionId == criterion.Id)
                    {
                        decimal fraction = evaluation.Score.Value / criterion.MaxScore;
                        result += fraction * (criterion.Weight / totalWeight);
                        break;
                    }
                }
            }

            return rounding.Round(result * 10);
        }
    }
}
