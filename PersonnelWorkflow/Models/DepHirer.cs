using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using static System.Net.Mime.MediaTypeNames;
using PersonnelWorkflow.Attributes;

namespace PersonnelWorkflow.Models
{
    public class DepHirer
    {
        public string UserNo { get; set; }
        public string UserName { get; set; }
        public string Depart { get; set; }
        public string DepName { get; set; }
        public string EMail { get; set; }
    }

    
}
