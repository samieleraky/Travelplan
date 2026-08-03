namespace Backend.Models
{
    public class BusCalendarException
    {
        public string ServiceId { get; set; } = "";
        public DateTime Date { get; set; }

        // 1 = tilføjet (kører denne dag), 2 = fjernet (kører ikke denne dag)
        public int ExceptionType { get; set; }
    }
}
