using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using static System.Net.Mime.MediaTypeNames;
using PersonnelWorkflow.Attributes;

namespace PersonnelWorkflow.Models;

public partial class ManagerAuthority
{
    public string EmployeeNo { get; set; }
    public string Authority { get; set; }
    public string EMail { get; set; }
}