using ScrapperApp.DTO;

public class RealEstateResponse
{
    public required List<RealEstateDTO> RealEstates { get; set; }
    public int Total { get; set; }
}

