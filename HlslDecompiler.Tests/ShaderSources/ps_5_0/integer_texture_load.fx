Texture2D<uint4> tu;
Texture2D<int4> ti;

float4 main() : SV_Target
{
	int2 t0 = ti.Load(int3(3, 4, 0)).yw;
	uint2 t1 = tu.Load(uint3(1, 2, 0)).xz;
	return float4((float2)uint2(t0.x + t1.x, t1.y), (float)t0.y, 1);
}
