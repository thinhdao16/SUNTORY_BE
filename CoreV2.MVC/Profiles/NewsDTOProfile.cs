using AutoMapper;

namespace CoreV2.MVC.Profiles
{
    public class NewsDTOProfile : Profile
    {
        public NewsDTOProfile()
        {

        }

        private List<ulong> ParseStringToUlong(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return new List<ulong>();
            }

            return input.Split(",")
                .Where(id => ulong.TryParse(id, out _))
                .Select(ulong.Parse)
                .ToList();
        }

        private List<int> ParseStringToInt(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return new List<int>();
            }

            return input.Split(",")
                .Where(id => int.TryParse(id, out _))
                .Select(int.Parse)
                .ToList();
        }
    }
}

