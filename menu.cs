using System.Globalization;

namespace Pos
{
    public sealed class Menu
    {
        private readonly Journal assessment;
        private readonly TextReader input;
        private readonly TextWriter output;

        public Menu(Journal assessment, TextReader input, TextWriter output)
        {
            this.assessment = assessment;
            this.input = input;
            this.output = output;
        }

        public void Run()
        {
            output.WriteLine("ПОС - преподавательская оценка студентов");
            output.WriteLine("Данные хранятся до выхода. Невыставленные оценки считаются нулями.");
            while (true)
            {
                output.WriteLine("\n1 - Добавить студента; 2 - Список студентов");
                output.WriteLine("3 - Добавить критерий; 4 - Рубрикатор");
                output.WriteLine("5 - Выставить или исправить оценку; 6 - Оценки студента");
                output.WriteLine("7 - Отменить оценку; 8 - Итоги; 9 - Экспорт CSV; 0 - Выход");
                try
                {
                    string command = ReadText("Выбор: ");
                    switch (command)
                    {
                        case "0":
                            return;
                        case "1":
                            assessment.AddStudent(ReadText("Имя студента: "));
                            output.WriteLine("Студент добавлен.");
                            break;
                        case "2":
                            PrintStudents();
                            break;
                        case "3":
                            AddCriterion();
                            break;
                        case "4":
                            PrintCriteria();
                            break;
                        case "5":
                            SetEvaluation();
                            break;
                        case "6":
                            PrintEvaluations(ChooseStudent());
                            break;
                        case "7":
                            CancelEvaluation();
                            break;
                        case "8":
                            PrintResults();
                            break;
                        case "9":
                            assessment.ExportResults("results.csv");
                            output.WriteLine("Итоги сохранены: results.csv");
                            break;
                        default:
                            output.WriteLine("Такого пункта нет.");
                            break;
                    }
                }
                catch (EndOfStreamException)
                {
                    output.WriteLine("\nВвод завершён.");
                    return;
                }
                catch (ArgumentException exception)
                {
                    output.WriteLine("Ошибка: " + exception.Message);
                }
                catch (FormatException exception)
                {
                    output.WriteLine("Ошибка: " + exception.Message);
                }
                catch (IOException exception)
                {
                    output.WriteLine("Не удалось записать файл: " + exception.Message);
                }
            }
        }

        private void AddCriterion()
        {
            string name = ReadText("Название критерия: ");
            decimal maximum = ReadDecimal("Максимальный балл: ");
            decimal weight = ReadDecimal("Вес (например, 40): ");
            assessment.AddCriterion(name, maximum, weight);
            output.WriteLine("Критерий добавлен.");
        }

        private void SetEvaluation()
        {
            Student student = ChooseStudent();
            Criterion criterion = ChooseCriterion();
            decimal value = ReadDecimal("Балл: ");
            assessment.SetEvaluation(student.Id, criterion.Id, value);
            output.WriteLine("Оценка сохранена. Предыдущее значение по этому критерию заменено.");
        }

        private void CancelEvaluation()
        {
            Student student = ChooseStudent();
            Criterion criterion = ChooseCriterion();
            assessment.CancelEvaluation(student.Id, criterion.Id);
            output.WriteLine("Оценка отменена.");
        }

        private void PrintStudents()
        {
            IReadOnlyList<Student> students = assessment.GetStudents();
            if (students.Count == 0)
            {
                output.WriteLine("Студентов пока нет.");
            }

            for (int i = 0; i < students.Count; i++)
            {
                output.WriteLine($"{i + 1}. {students[i].Name}");
            }
        }

        private void PrintCriteria()
        {
            IReadOnlyList<Criterion> criteria = assessment.GetCriteria();
            if (criteria.Count == 0)
            {
                output.WriteLine("Критериев пока нет.");
            }

            for (int i = 0; i < criteria.Count; i++)
            {
                Criterion criterion = criteria[i];
                output.WriteLine($"{i + 1}. {criterion.Name}, максимум: {criterion.MaxScore}, вес: {criterion.Weight}");
            }
        }

        private Student ChooseStudent()
        {
            PrintStudents();
            IReadOnlyList<Student> students = assessment.GetStudents();
            return students[ReadIndex(students.Count)];
        }

        private Criterion ChooseCriterion()
        {
            PrintCriteria();
            IReadOnlyList<Criterion> criteria = assessment.GetCriteria();
            return criteria[ReadIndex(criteria.Count)];
        }

        private int ReadIndex(int count)
        {
            int number = int.Parse(ReadText("Номер в списке: "));
            if (number < 1 || number > count)
            {
                throw new ArgumentException("Укажите существующий номер из списка.");
            }

            return number - 1;
        }

        private void PrintEvaluations(Student student)
        {
            IReadOnlyList<Evaluation> evaluations = assessment.GetEvaluations(student.Id);
            output.WriteLine("Оценки: " + student.Name);
            foreach (Criterion criterion in assessment.GetCriteria())
            {
                Evaluation? found = null;
                foreach (Evaluation evaluation in evaluations)
                {
                    if (evaluation.CriterionId == criterion.Id)
                    {
                        found = evaluation;
                        break;
                    }
                }

                if (found == null)
                {
                    output.WriteLine(criterion.Name + ": не выставлена");
                }
                else
                {
                    output.WriteLine($"{criterion.Name}: {found.Score.Value} / {criterion.MaxScore}");
                }
            }
        }

        private void PrintResults()
        {
            IReadOnlyList<Result> results = assessment.GetResults();
            if (results.Count == 0)
            {
                output.WriteLine("Ведомость пуста.");
            }

            foreach (Result result in results)
            {
                output.WriteLine(FormattableString.Invariant(
                    $"{result.StudentName}: {result.Score:0.##} / 10, оценено {result.GradedCriteria} из {result.TotalCriteria}"));
            }
        }

        private string ReadText(string prompt)
        {
            output.Write(prompt);
            string? line = input.ReadLine();
            if (line == null)
            {
                throw new EndOfStreamException();
            }

            return line.Trim();
        }

        private decimal ReadDecimal(string prompt)
        {
            return decimal.Parse(ReadText(prompt).Replace(',', '.'), CultureInfo.InvariantCulture);
        }

        public void RunDemo()
        {
            output.WriteLine("ПОС: пример работы");
            Student anna = assessment.AddStudent("Анна Смирнова");
            Student boris = assessment.AddStudent("Борис Петров");
            Criterion practice = assessment.AddCriterion("Практика", 10, 40);
            Criterion exam = assessment.AddCriterion("Экзамен", 20, 60);
            PrintStudents();
            PrintCriteria();

            assessment.SetEvaluation(anna.Id, practice.Id, 8);
            assessment.SetEvaluation(anna.Id, exam.Id, 15);
            assessment.SetEvaluation(boris.Id, practice.Id, 6);
            output.WriteLine("\nЭкзамен Бориса пока не оценён:");
            PrintResults();

            assessment.SetEvaluation(boris.Id, exam.Id, 10);
            assessment.SetEvaluation(boris.Id, exam.Id, 14);
            output.WriteLine("\nПосле исправления:");
            PrintEvaluations(boris);
            PrintResults();

            assessment.CancelEvaluation(boris.Id, exam.Id);
            output.WriteLine("\nПосле отмены экзамена Бориса:");
            PrintResults();
            assessment.SetEvaluation(boris.Id, exam.Id, 14);

            try
            {
                assessment.SetEvaluation(anna.Id, exam.Id, 21);
            }
            catch (ArgumentException exception)
            {
                output.WriteLine("\n21 балл из 20: " + exception.Message);
            }

            try
            {
                assessment.SetEvaluation(anna.Id, Guid.Empty, 5);
            }
            catch (ArgumentException exception)
            {
                output.WriteLine("Чужой критерий: " + exception.Message);
            }

            output.WriteLine("\nИтоги:");
            PrintResults();
            assessment.ExportResults("results.csv");
            output.WriteLine("Экспорт выполнен: results.csv");
        }
    }
}
