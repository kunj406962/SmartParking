namespace SmartParking.Exceptions;

public class ParkingFullException : Exception
{
  public ParkingFullException(string message) : base(message) { }

  public ParkingFullException(string message, Exception innerException)
      : base(message, innerException) { }
}
