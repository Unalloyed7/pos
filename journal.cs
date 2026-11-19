namespace Pos
{
    public sealed class Journal
    {
        private readonly ICourseRepository repository;
        private readonly ScoreCalculator calculator;
        private readonly CsvExport exporter;

        public Journal() : this(new DecimalRounding())
        {
        }

        public Journal(IRounding rounding)
        {
            repository = new CourseRepository();
            exporter = new CsvExport();
            calculator = new ScoreCalculator(rounding);
        }

        public Student AddStudent(string name)
        {
            Course course = repository.Get();
            Student student = course.AddStudent(name);
            repository.Save(course);
            return student;
        }

        public Criterion AddCriterion(string name, decimal maxScore, decimal weight)
        {
            Course course = repository.Get();
            Criterion criterion = course.AddCriterion(name, maxScore, weight);
            repository.Save(course);
            return criterion;
        }

        public void SetEvaluation(Guid studentId, Guid criterionId, decimal value)
        {
            Course course = repository.Get();
            course.SetEvaluation(studentId, criterionId, value);
            repository.Save(course);
        }

        public bool CancelEvaluation(Guid studentId, Guid criterionId)
        {
            Course course = repository.Get();
            bool removed = course.CancelEvaluation(studentId, criterionId);
            repository.Save(course);

            return removed;
        }

        public IReadOnlyList<Student> GetStudents()
        {
            return repository.Get().GetStudents();
        }

        public IReadOnlyList<Criterion> GetCriteria()
        {
            return repository.Get().GetCriteria();
        }

        public IReadOnlyList<Evaluation> GetEvaluations(Guid studentId)
        {
            return repository.Get().GetEvaluations(studentId);
        }

        public IReadOnlyList<Result> GetResults()
        {
            Course course = repository.Get();
            List<Result> results = new List<Result>();
            foreach (Student student in course.GetStudents())
            {
                decimal score = calculator.Calculate(course, student.Id);
                int graded = course.GetEvaluations(student.Id).Count;
                results.Add(new Result(student.Id, student.Name, score, graded, course.GetCriteria().Count));
            }

            return results.AsReadOnly();
        }

        public void ExportResults(string path)
        {
            exporter.Export(path, GetResults());
        }
    }
}
