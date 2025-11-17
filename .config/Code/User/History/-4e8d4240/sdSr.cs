using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace api.Model;

public class Course
{
    public string Name { get; set; }

    public int Id { get; set; } //this will be a primary key in the database
    [NotMapped] public List<Obstacle> Obstacles { get; set; } = new(); //this is all done nullable for the sake of the database, feel free to delete later
    [NotMapped] public Obstacle Antenna { get; set; }
    [NotMapped] public List<Position> StartingPositions { get; set; } = new();


    public void AddObstacle(Obstacle obstacle)
    {
        //There should be only one obstacle per square - except for walls. Walls should not overlap.
        //However seeing as all maps are hardcoded, we do not need to controll this
        //Later in development if there is time for it, we can implement checking
        //to avoid overlapping obstacles.
        ArgumentNullException.ThrowIfNull(obstacle);
        Obstacles.Add(obstacle);
    }

    public Course() { } // use this for entity framework

    public Course(string name) //use this generally
    {
        Name = name;

    }

    public void Clear()
    {
        Obstacles = new();
    }

    public List<Obstacle> ObstaclesAt(Position pos)
    {
        List<Obstacle> obstacles = [];
        foreach (Obstacle obstacle in Obstacles)
        {
            if (obstacle.Position.Equals(pos))
            {
                obstacles.Add(obstacle);
            }
        }
        if (obstacles.Count == 0) obstacles.Add(new Empty(pos));

        return obstacles;
    }

    public (int minX, int maxX, int minY, int maxY) GetBoardBounds()
    {
        var xs = Obstacles.Select(o => o.Position.X);
        var ys = Obstacles.Select(o => o.Position.Y);

        return (xs.Min(), xs.Max(), ys.Min(), ys.Max());
    }

}