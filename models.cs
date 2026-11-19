namespace Pos
{
    public sealed class Student
    {
        public Guid Id { get; }
        public string Name { get; }

        public Student(string name)
        {
            Id = Guid.NewGuid();
            Name = name;
        }
    }

    public sealed class Criterion
    {
        public Guid Id { get; }
        public string Name { get; }
        public decimal MaxScore { get; }
        public decimal Weight { get; }

        public Criterion(string name, decimal maxScore, decimal weight)
        {
            if (maxScore <= 0 || weight <= 0)
            {
                throw new ArgumentException("Максимум и вес должны быть больше нуля.");
            }

            Id = Guid.NewGuid();
            Name = name;
            MaxScore = maxScore;
            Weight = weight;
        }
    }

    public readonly struct Score : IEquatable<Score>
    {
        public decimal Value { get; }

        public Score(decimal value)
        {
            if (value < 0)
            {
                throw new ArgumentException("Балл не может быть отрицательным.");
            }

            Value = value;
        }

        public bool Equals(Score other)
        {
            return Value == other.Value;
        }

        public override bool Equals(object? obj)
        {
            return obj is Score other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value.GetHashCode();
        }
    }

    public sealed class Evaluation
    {
        public Guid StudentId { get; }
        public Guid CriterionId { get; }
        public Score Score { get; }

        internal Evaluation(Guid studentId, Guid criterionId, Score score)
        {
            StudentId = studentId;
            CriterionId = criterionId;
            Score = score;
        }
    }

    public sealed class Course
    {
        private readonly List<Student> students = new List<Student>();
        private readonly List<Criterion> criteria = new List<Criterion>();
        private readonly List<Evaluation> evaluations = new List<Evaluation>();

        public Student AddStudent(string name)
        {
            Student student = new Student(name);
            students.Add(student);
            return student;
        }

        public Criterion AddCriterion(string name, decimal maxScore, decimal weight)
        {
            Criterion criterion = new Criterion(name, maxScore, weight);
            criteria.Add(criterion);
            return criterion;
        }

        public void SetEvaluation(Guid studentId, Guid criterionId, decimal value)
        {
            Evaluation evaluation = EvaluationFactory.Create(this, studentId, criterionId, value);
            for (int i = 0; i < evaluations.Count; i++)
            {
                if (evaluations[i].StudentId == studentId && evaluations[i].CriterionId == criterionId)
                {
                    evaluations[i] = evaluation;
                    return;
                }
            }

            evaluations.Add(evaluation);
        }

        public bool CancelEvaluation(Guid studentId, Guid criterionId)
        {
            GetStudent(studentId);
            GetCriterion(criterionId);
            for (int i = 0; i < evaluations.Count; i++)
            {
                if (evaluations[i].StudentId == studentId && evaluations[i].CriterionId == criterionId)
                {
                    evaluations.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        public Student GetStudent(Guid id)
        {
            foreach (Student student in students)
            {
                if (student.Id == id)
                {
                    return student;
                }
            }

            throw new ArgumentException("Студент не найден на курсе.");
        }

        public Criterion GetCriterion(Guid id)
        {
            foreach (Criterion criterion in criteria)
            {
                if (criterion.Id == id)
                {
                    return criterion;
                }
            }

            throw new ArgumentException("Критерия нет в рубрикаторе курса.");
        }

        public IReadOnlyList<Student> GetStudents()
        {
            return new List<Student>(students).AsReadOnly();
        }

        public IReadOnlyList<Criterion> GetCriteria()
        {
            return new List<Criterion>(criteria).AsReadOnly();
        }

        public IReadOnlyList<Evaluation> GetEvaluations(Guid studentId)
        {
            GetStudent(studentId);
            List<Evaluation> result = new List<Evaluation>();
            foreach (Evaluation evaluation in evaluations)
            {
                if (evaluation.StudentId == studentId)
                {
                    result.Add(evaluation);
                }
            }

            return result.AsReadOnly();
        }
    }

    public static class EvaluationFactory
    {
        public static Evaluation Create(Course course, Guid studentId, Guid criterionId, decimal value)
        {
            course.GetStudent(studentId);
            Criterion criterion = course.GetCriterion(criterionId);
            Score score = new Score(value);

            if (score.Value > criterion.MaxScore)
            {
                throw new ArgumentException($"По критерию «{criterion.Name}» максимум {criterion.MaxScore} баллов.");
            }

            return new Evaluation(studentId, criterionId, score);
        }
    }

    public sealed class Result
    {
        public Guid StudentId { get; }
        public string StudentName { get; }
        public decimal Score { get; }
        public int GradedCriteria { get; }
        public int TotalCriteria { get; }

        public Result(Guid studentId, string studentName, decimal score, int gradedCriteria, int totalCriteria)
        {
            StudentId = studentId;
            StudentName = studentName;
            Score = score;
            GradedCriteria = gradedCriteria;
            TotalCriteria = totalCriteria;
        }
    }
}
