namespace HonestPlatesMVC.Models.Objects;

// What the Error page shows: the ID of the request that failed (helps find it in the server log).
public class ErrorViewModel
{
    public string RequestId { get; set; }

    public bool ShowRequestId
    {
        get { return !string.IsNullOrEmpty(RequestId); }
    }
}
