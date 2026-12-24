namespace TienLinh;

public sealed record SceneMovePlan(
    double TargetNormalizedX,
    double TargetNormalizedY,
    bool RequiresFlight,
    SceneSpot? DestinationSpot
);

public sealed class SceneNavigationEngine
{
    public bool IsPointInWalkableArea(SceneDefinition scene, double nx, double ny)
    {
        if (nx is < 0 or > 1 || ny is < 0 or > 1) return false;
        if (scene.BlockedPolygons.Any(b => PointInPolygon(nx, ny, b.Points)))
            return false;
        return scene.WalkablePolygons.Any(w => PointInPolygon(nx, ny, w.Points));
    }

    public NormalizedPoint ClampToNearestWalkable(SceneDefinition scene, double nx, double ny)
    {
        nx = Math.Clamp(nx, 0, 1);
        ny = Math.Clamp(ny, 0, 1);
        if (IsPointInWalkableArea(scene, nx, ny))
            return new(nx, ny);

        NormalizedPoint best = new(0.5, 0.78);
        double bestDistSq = double.MaxValue;

        foreach (var poly in scene.WalkablePolygons)
        {
            if (poly.Points.Count < 3) continue;
            for (int i = 0; i < poly.Points.Count; i++)
            {
                var a = poly.Points[i];
                var b = poly.Points[(i + 1) % poly.Points.Count];
                var proj = ClosestPointOnSegment(nx, ny, a.X, a.Y, b.X, b.Y);
                if (scene.BlockedPolygons.Any(bl => PointInPolygon(proj.X, proj.Y, bl.Points)))
                    continue;
                double d2 = DistSq(nx, ny, proj.X, proj.Y);
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = proj;
                }
            }
        }

        if (bestDistSq < double.MaxValue) return best;

        var fallbackSpot = scene.Spots.FirstOrDefault();
        return fallbackSpot != null ? new(fallbackSpot.X, fallbackSpot.Y) : best;
    }

    public SceneSpot? FindNearestSpot(SceneDefinition scene, SceneSpotKind kind, double nx, double ny)
    {
        return scene.Spots
            .Where(s => s.Kind == kind)
            .OrderBy(s => DistSq(nx, ny, s.X, s.Y))
            .FirstOrDefault();
    }

    public SceneSpot? FindRandomSpot(SceneDefinition scene, SceneSpotKind? kind, Random rng)
    {
        var candidates = kind.HasValue
            ? scene.Spots.Where(s => s.Kind == kind.Value).ToList()
            : scene.Spots.ToList();
        if (candidates.Count == 0) return null;
        return candidates[rng.Next(candidates.Count)];
    }

    public NormalizedPoint? FindRandomWalkablePoint(SceneDefinition scene, Random rng)
    {
        var validPolys = scene.WalkablePolygons.Where(p => p.Points.Count >= 3).ToList();
        if (validPolys.Count == 0) return null;

        var poly = validPolys[rng.Next(validPolys.Count)];
        double minX = poly.Points.Min(p => p.X), maxX = poly.Points.Max(p => p.X);
        double minY = poly.Points.Min(p => p.Y), maxY = poly.Points.Max(p => p.Y);

        for (int attempt = 0; attempt < 24; attempt++)
        {
            double rx = minX + rng.NextDouble() * Math.Max(0.01, maxX - minX);
            double ry = minY + rng.NextDouble() * Math.Max(0.01, maxY - minY);
            if (IsPointInWalkableArea(scene, rx, ry))
                return new(rx, ry);
        }

        // Fallback to polygon centroid
        double cx = poly.Points.Average(p => p.X);
        double cy = poly.Points.Average(p => p.Y);
        return ClampToNearestWalkable(scene, cx, cy);
    }

    public NormalizedPoint? FindRandomFlightPoint(SceneDefinition scene, Random rng)
    {
        var routes = scene.FlightRoutes.Where(r => r.Points.Count >= 2).ToList();
        if (routes.Count == 0) return null;

        var route = routes[rng.Next(routes.Count)];
        if (route.Points.Count >= 3)
        {
            double minX = route.Points.Min(p => p.X), maxX = route.Points.Max(p => p.X);
            double minY = route.Points.Min(p => p.Y), maxY = route.Points.Max(p => p.Y);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                double rx = minX + rng.NextDouble() * Math.Max(0.01, maxX - minX);
                double ry = minY + rng.NextDouble() * Math.Max(0.01, maxY - minY);
                if (PointInPolygon(rx, ry, route.Points))
                    return new(rx, ry);
            }
            return new(route.Points.Average(p => p.X), route.Points.Average(p => p.Y));
        }

        var a = route.Points[0];
        var b = route.Points[1];
        double u = rng.NextDouble();
        return new(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u);
    }

    public NormalizedPoint? FindRandomPointInActivityZone(SceneDefinition scene, SceneSpotKind kind, Random rng)
    {
        var zones = scene.ActivityZones.Where(z => z.Kind == kind && z.Points.Count >= 3).ToList();
        if (zones.Count == 0) return null;

        var zone = zones[rng.Next(zones.Count)];
        double minX = zone.Points.Min(p => p.X), maxX = zone.Points.Max(p => p.X);
        double minY = zone.Points.Min(p => p.Y), maxY = zone.Points.Max(p => p.Y);
        for (int attempt = 0; attempt < 24; attempt++)
        {
            double rx = minX + rng.NextDouble() * Math.Max(0.01, maxX - minX);
            double ry = minY + rng.NextDouble() * Math.Max(0.01, maxY - minY);
            if (PointInPolygon(rx, ry, zone.Points))
                return new(rx, ry);
        }
        return new(zone.Points.Average(p => p.X), zone.Points.Average(p => p.Y));
    }

    public SceneMovePlan PlanMove(SceneDefinition scene, double fromNx, double fromNy, double toNx, double toNy, bool allowFlight = true, SceneSpot? spot = null)
    {
        bool startWalkable = IsPointInWalkableArea(scene, fromNx, fromNy);
        bool endWalkable = IsPointInWalkableArea(scene, toNx, toNy);

        if (spot?.Kind is SceneSpotKind.Sleep or SceneSpotKind.SwordMount)
        {
            return new SceneMovePlan(spot.X, spot.Y, true, spot);
        }

        if (!startWalkable || !endWalkable)
        {
            if (allowFlight)
                return new SceneMovePlan(Math.Clamp(toNx, 0.05, 0.95), Math.Clamp(toNy, 0.15, 0.92), true, spot);
            var clamped = ClampToNearestWalkable(scene, toNx, toNy);
            return new SceneMovePlan(clamped.X, clamped.Y, false, spot);
        }

        int startPoly = FindContainingPolygonIndex(scene, fromNx, fromNy);
        int endPoly = FindContainingPolygonIndex(scene, toNx, toNy);
        double dist = Math.Sqrt(DistSq(fromNx, fromNy, toNx, toNy));

        // Only require flight on ground moves if jumping between disconnected polygons (e.g. two separate islands)
        bool requiresFlight = allowFlight && startPoly != endPoly;
        return new SceneMovePlan(toNx, toNy, requiresFlight, spot);
    }

    public bool IsDraggedOutOfScene(SceneDefinition scene, double nx, double ny, double margin = 0.08)
    {
        if (IsPointInWalkableArea(scene, nx, ny)) return false;
        var nearest = ClampToNearestWalkable(scene, nx, ny);
        double dist = Math.Sqrt(DistSq(nx, ny, nearest.X, nearest.Y));
        bool nearSpot = scene.Spots.Any(s => Math.Sqrt(DistSq(nx, ny, s.X, s.Y)) <= margin);
        return dist > margin && !nearSpot;
    }

    public static (double ScreenX, double ScreenY) ToScreenCoordinates(
        double nx, double ny, int screenX, int screenY, int screenW, int screenH, double petW, double petH)
    {
        double footX = screenX + Math.Clamp(nx, 0, 1) * screenW;
        double footY = screenY + Math.Clamp(ny, 0, 1) * screenH;
        double x = Math.Clamp(footX - petW * 0.5, screenX, Math.Max(screenX, screenX + screenW - petW));
        double y = Math.Clamp(footY - petH * 0.88, screenY, Math.Max(screenY, screenY + screenH - petH));
        return (x, y);
    }

    public static (double Nx, double Ny) ToNormalizedCoordinates(
        double x, double y, int screenX, int screenY, int screenW, int screenH, double petW, double petH)
    {
        double footX = x + petW * 0.5;
        double footY = y + petH * 0.88;
        double nx = screenW > 0 ? Math.Clamp((footX - screenX) / screenW, 0, 1) : 0.5;
        double ny = screenH > 0 ? Math.Clamp((footY - screenY) / screenH, 0, 1) : 0.78;
        return (nx, ny);
    }

    static int FindContainingPolygonIndex(SceneDefinition scene, double nx, double ny)
    {
        for (int i = 0; i < scene.WalkablePolygons.Count; i++)
        {
            if (PointInPolygon(nx, ny, scene.WalkablePolygons[i].Points))
                return i;
        }
        return -1;
    }

    public static bool PointInPolygon(double x, double y, IReadOnlyList<NormalizedPoint> poly)
    {
        if (poly.Count < 3) return false;
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            double xi = poly[i].X, yi = poly[i].Y;
            double xj = poly[j].X, yj = poly[j].Y;
            bool intersect = ((yi > y) != (yj > y)) &&
                             (x < (xj - xi) * (y - yi) / ((yj - yi) == 0 ? 1e-9 : (yj - yi)) + xi);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    static NormalizedPoint ClosestPointOnSegment(double px, double py, double ax, double ay, double bx, double by)
    {
        double dx = bx - ax, dy = by - ay;
        double len2 = dx * dx + dy * dy;
        if (len2 <= 1e-12) return new(ax, ay);
        double t = Math.Clamp(((px - ax) * dx + (py - ay) * dy) / len2, 0, 1);
        return new(ax + t * dx, ay + t * dy);
    }

    static double DistSq(double ax, double ay, double bx, double by) =>
        (ax - bx) * (ax - bx) + (ay - by) * (ay - by);
}
