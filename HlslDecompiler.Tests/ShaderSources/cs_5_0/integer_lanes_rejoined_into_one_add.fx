cbuffer C : register(b0)
{
	float Weights[64];
};

Buffer<uint4> Prefix;
StructuredBuffer<float3> Points : register(t1);
RWStructuredBuffer<float3> Out : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = Prefix.Load(sv_dispatchthreadid.x * 2).x;
	uint t1 = Prefix.Load(sv_dispatchthreadid.x * 2).y;
	uint2 t2 = uint2(min(Prefix.Load(2 * sv_dispatchthreadid.x + 1).x - 1, 12), t0 * 2);
	int t3 = (t0 << 1) | 1;
	uint2 t4 = uint2(t0, t1) + int2(-1, 1);
	float3 t5 = 0;
	float3 t6 = 0;
	uint t7 = 2;
	for (uint t8 = 4; t8 < t2.x; t8 = t8 + 2) {
		float3 t9 = Points[t8 + 1];
		float3 t10 = Points[t8 + 2];
		t5 = t9 * Weights[t7 * 2 + t3] + t10 * Weights[(t7 + 1) % t0 * 2 + t2.y] + t5;
		t6 = t9 * Weights[(t4.x + t7) % t0 * 2 + t3] + t10 * Weights[(t7 + 1 + t0 - 1) % t0 * 2 + t2.y] + t6;
		t7 = t7 + 1;
	}
	Out[sv_dispatchthreadid.x] = t6 * (float)(t4.y % t1) + t5;
}
