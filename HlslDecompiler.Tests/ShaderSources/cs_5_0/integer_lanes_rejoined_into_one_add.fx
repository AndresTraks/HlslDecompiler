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
	int3 t3 = int3((1 & 1) | ((t0 << 1) & -2), t0 - 1, t1 + 1);
	float3 t4 = 0;
	float3 t5 = 0;
	uint t6 = 2;
	for (uint t7 = 4; t7 < t2.x; t7 = t7 + 2) {
		float3 t8 = Points[t7 + 1];
		float3 t9 = Points[t7 + 2];
		t4 = t8 * Weights[t3.x + t6 * 2] + t9 * Weights[t2.y + (t6 + 1) % t0 * 2] + t4;
		t5 = t8 * Weights[t3.x + (t3.y + t6) % t0 * 2] + t9 * Weights[t2.y + (t6 + 1 + t0 - 1) % t0 * 2] + t5;
		t6 = t6 + 1;
	}
	Out[sv_dispatchthreadid.x] = t5 * (float)(t3.z % t1) + t4;
}
