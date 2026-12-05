using ArmiVit.Models;

namespace ArmiVit.Models.ViewsModel
{
    public class AboutPageViewModel
    {
        public AboutPage About { get; set; }

        public List<Service> Services { get; set; }

        public List<TrainingProgram> Programs { get; set; }

        public List<Certificate> certificates{ get; set; }
    }
}

