namespace Pos.Tests
{
    public sealed class DomainTests
    {
        [Fact]
        public void StudentsWithSameNameHaveDifferentIds()
        {
            Student first = new Student("Иван Петров");
            Student second = new Student("Иван Петров");
            Assert.NotEqual(first.Id, second.Id);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(-1, 1)]
        [InlineData(10, 0)]
        [InlineData(10, -1)]
        public void CriterionNeedsPositiveMaximumAndWeight(int maximum, int weight)
        {
            Assert.Throws<ArgumentException>(() => new Criterion("Экзамен", maximum, weight));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(11)]
        public void InvalidEvaluationDoesNotReplacePreviousValue(int value)
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion criterion = course.AddCriterion("Практика", 10, 1);
            course.SetEvaluation(student.Id, criterion.Id, 8);

            Assert.Throws<ArgumentException>(() => course.SetEvaluation(student.Id, criterion.Id, value));

            Evaluation evaluation = Assert.Single(course.GetEvaluations(student.Id));
            Assert.Equal(8m, evaluation.Score.Value);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(10)]
        public void EvaluationAllowsBothBoundaries(int value)
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion criterion = course.AddCriterion("Практика", 10, 1);
            course.SetEvaluation(student.Id, criterion.Id, value);
            Assert.Equal((decimal)value, Assert.Single(course.GetEvaluations(student.Id)).Score.Value);
        }

        [Fact]
        public void EvaluationCannotReferToAnotherCourse()
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion criterion = course.AddCriterion("Практика", 10, 1);
            Course another = new Course();
            Criterion foreignCriterion = another.AddCriterion("Практика", 10, 1);
            Student foreignStudent = another.AddStudent("Анна");

            Assert.Throws<ArgumentException>(() => course.SetEvaluation(student.Id, foreignCriterion.Id, 5));
            Assert.Throws<ArgumentException>(() => course.SetEvaluation(foreignStudent.Id, criterion.Id, 5));
            Assert.Empty(course.GetEvaluations(student.Id));
        }

        [Fact]
        public void EvaluationCanBeReplacedAndCancelled()
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion criterion = course.AddCriterion("Практика", 10, 1);
            course.SetEvaluation(student.Id, criterion.Id, 5);
            course.SetEvaluation(student.Id, criterion.Id, 9);
            Evaluation evaluation = Assert.Single(course.GetEvaluations(student.Id));
            Assert.Equal(9m, evaluation.Score.Value);

            Assert.True(course.CancelEvaluation(student.Id, criterion.Id));
            Assert.False(course.CancelEvaluation(student.Id, criterion.Id));
            Assert.Empty(course.GetEvaluations(student.Id));
        }

        [Fact]
        public void CollectionsCannotBeChangedOutsideCourse()
        {
            Course course = new Course();
            course.AddStudent("Анна");
            IReadOnlyList<Student> snapshot = course.GetStudents();
            IList<Student> list = (IList<Student>)snapshot;
            Assert.Throws<NotSupportedException>(() => list.Clear());
            course.AddStudent("Борис");
            Assert.Single(snapshot);
        }

        [Fact]
        public void ScoreIsComparedByValue()
        {
            Score first = new Score(7.5m);
            Score second = new Score(7.50m);
            Assert.Equal(first, second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
            Assert.NotEqual(first, new Score(8));
        }
    }

    public sealed class FinalScoreTests
    {
        [Fact]
        public void ScoreUsesWeightsAndDifferentMaximums()
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion practice = course.AddCriterion("Практика", 10, 40);
            Criterion exam = course.AddCriterion("Экзамен", 20, 60);
            course.SetEvaluation(student.Id, practice.Id, 8);
            course.SetEvaluation(student.Id, exam.Id, 15);

            ScoreCalculator calculator = new ScoreCalculator(new DecimalRounding());
            Assert.Equal(7.7m, calculator.Calculate(course, student.Id));
        }

        [Fact]
        public void MissingEvaluationCountsAsZeroAndCancellationUpdatesScore()
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion practice = course.AddCriterion("Практика", 10, 40);
            Criterion exam = course.AddCriterion("Экзамен", 20, 60);
            ScoreCalculator calculator = new ScoreCalculator(new DecimalRounding());
            Assert.Equal(0m, calculator.Calculate(course, student.Id));

            course.SetEvaluation(student.Id, practice.Id, 8);
            Assert.Equal(3.2m, calculator.Calculate(course, student.Id));
            course.SetEvaluation(student.Id, exam.Id, 20);
            Assert.Equal(9.2m, calculator.Calculate(course, student.Id));
            course.CancelEvaluation(student.Id, exam.Id);
            Assert.Equal(3.2m, calculator.Calculate(course, student.Id));
        }

        [Fact]
        public void NewCriterionImmediatelyChangesFinalScore()
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion exam = course.AddCriterion("Экзамен", 20, 1);
            course.SetEvaluation(student.Id, exam.Id, 20);
            ScoreCalculator calculator = new ScoreCalculator(new DecimalRounding());
            Assert.Equal(10m, calculator.Calculate(course, student.Id));

            course.AddCriterion("Практика", 10, 1);
            Assert.Equal(5m, calculator.Calculate(course, student.Id));
        }

        [Fact]
        public void DifferentRoundingStrategiesAreActuallyUsed()
        {
            Course course = new Course();
            Student student = course.AddStudent("Анна");
            Criterion criterion = course.AddCriterion("Практика", 10, 1);
            course.SetEvaluation(student.Id, criterion.Id, 7.555m);
            ScoreCalculator precise = new ScoreCalculator(new DecimalRounding());
            ScoreCalculator whole = new ScoreCalculator(new IntegerRounding());
            Assert.Equal(7.56m, precise.Calculate(course, student.Id));
            Assert.Equal(8m, whole.Calculate(course, student.Id));
            Assert.Equal(8m, new IntegerRounding().Round(7.5m));
        }
    }

    public sealed class ScenarioTests
    {
        [Fact]
        public void ExportUsesCurrentEvaluations()
        {
            string path = Path.Combine(Path.GetTempPath(), "pos-test-" + Guid.NewGuid() + ".csv");
            try
            {
                Journal assessment = new Journal();
                Student student = assessment.AddStudent("Анна");
                Criterion criterion = assessment.AddCriterion("Практика", 10, 1);
                assessment.SetEvaluation(student.Id, criterion.Id, 8);
                assessment.ExportResults(path);
                Assert.Contains(";8;1;1", File.ReadAllText(path));

                assessment.CancelEvaluation(student.Id, criterion.Id);
                assessment.ExportResults(path);
                Assert.Contains(";0;0;1", File.ReadAllText(path));
                Assert.DoesNotContain(";8;1;1", File.ReadAllText(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void RoundingRuleCanBeChanged()
        {
            Journal assessment = new Journal(new IntegerRounding());
            Student student = assessment.AddStudent("Анна");
            Criterion criterion = assessment.AddCriterion("Практика", 10, 1);
            assessment.SetEvaluation(student.Id, criterion.Id, 7.5m);
            Assert.Equal(8m, Assert.Single(assessment.GetResults()).Score);
        }

        [Fact]
        public void ConsoleContinuesAfterInvalidScore()
        {
            string script = "1\nАнна\n3\nПрактика\n10\n1\n5\n1\n1\n12\n8\n0\n";
            using (StringReader input = new StringReader(script))
            using (StringWriter output = new StringWriter())
            {
                Menu application = new Menu(new Journal(), input, output);
                application.Run();
                string text = output.ToString();
                Assert.Contains("максимум 10 баллов", text);
                Assert.Contains("Анна: 0 / 10, оценено 0 из 1", text);
            }
        }

        [Fact]
        public void CsvKeepsNamesWithQuotesAndSemicolons()
        {
            string path = Path.Combine(Path.GetTempPath(), "pos-test-" + Guid.NewGuid() + ".csv");
            try
            {
                List<Result> results = new List<Result>();
                results.Add(new Result(Guid.NewGuid(), "Иван; \"Петров\"", 7.7m, 2, 2));
                new CsvExport().Export(path, results);
                string text = File.ReadAllText(path);
                Assert.Contains("\"Иван; \"\"Петров\"\"\";7.7;2;2", text);
                Assert.Contains("student_name;score", text);
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
