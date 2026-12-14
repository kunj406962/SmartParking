namespace SmartParking.Exceptions;

public class InvalidVehicleException : Exception
{
  public InvalidVehicleException(string message) : base(message) { }

  public InvalidVehicleException(string message, Exception innerException)
      : base(message, innerException) { }
}

