using Microsoft.AspNetCore.Mvc.Rendering;
using PersonnelWorkflow.Models;

namespace PersonnelWorkflow.Services
{
    public interface IFundingService
    {
        List<SelectListItem> GetPlansByFundingSource(string fundingSource,string usercard);
        Object GetPlanDetail(string planName,string fundingSource, string usercard);
        Studentinfo GetStudentInfo(string studentId);

        DepHirer GetDepHirerInfo(string usercard);

    }
}
