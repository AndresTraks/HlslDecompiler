Texture2D<float> depth;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = (int2)sv_position.xy;
	int t1 = t0.y * 2;
	int2 t2 = int2(t0.x * 2, t1) + 1;
	float t3 = min(min(min(depth.Load(int3(t0.x * 2, t1, 0)), 1), depth.Load(int3(t0.x * 2, t1, 0) + int3(1, 0, 0))), depth.Load(int3(t0.x * 2, t2.y, 0)));
	return min(t3, depth.Load(int3(t2, 0)));
}
