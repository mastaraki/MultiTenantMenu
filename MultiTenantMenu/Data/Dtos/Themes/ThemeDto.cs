namespace MultiTenantMenu.Data.Dtos.Themes
{
    public class ThemeDto
    {       
            public int Id { get; set; }

            public string Name { get; set; }


            public bool IsDark { get; set; }

            public bool IsActive { get; set; } = true;
        }
}
