namespace SmartParking.Exceptions;

public class InvalidSpotException : Exception
{
  public InvalidSpotException(string message) : base(message) { }

  public InvalidSpotException(string message, Exception innerException)
      : base(message, innerException) { }
}
