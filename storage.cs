using System.Globalization;
using System.Text;

namespace Pos
{
    public interface ICourseRepository
    {
        Course Get();
        void Save(Course course);
    }

    public sealed class CourseRepository : ICourseRepository
    {
        private Course course = new Course();

        public Course Get()
        {
            return course;
        }

        public void Save(Course course)
        {
            this.course = course;
        }
    }

    public sealed class CsvExport
    {
        public void Export(string path, IReadOnlyList<Result> results)
        {
            using (StreamWriter writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                writer.WriteLine("student_id;student_name;score;graded_criteria;total_criteria");
                foreach (Result result in results)
                {
                    string name = Escape(result.StudentName);
                    string score = result.Score.ToString("0.##", CultureInfo.InvariantCulture);
                    writer.WriteLine($"{result.StudentId};{name};{score};{result.GradedCriteria};{result.TotalCriteria}");
                }
            }
        }

        private static string Escape(string value)
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
