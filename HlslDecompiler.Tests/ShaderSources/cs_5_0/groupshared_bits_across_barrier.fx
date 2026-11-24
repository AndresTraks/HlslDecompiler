float bias;

Texture2D<float> depth;
RWStructuredBuffer<uint> bounds : register(u0);

groupshared uint g0[64];
groupshared int g1[64];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	float t0 = depth.Load(int3(i.sv_dispatchthreadid.xy, 0)).x;
	g0[i.sv_groupindex] = asuint(t0);
	g1[i.sv_groupindex] = ~asint(min(t0, bias));
	GroupMemoryBarrierWithGroupSync();
	uint t1 = i.sv_groupindex ^ 1;
	int t2 = g0[t1];
	GroupMemoryBarrierWithGroupSync();
	InterlockedMax(g0[i.sv_groupindex], (uint)t2);
	GroupMemoryBarrierWithGroupSync();
	int t3 = g0[i.sv_groupindex];
	bounds[i.sv_dispatchthreadid.x] = 65536 * f32tof16(asfloat(t3)) + f32tof16(saturate(asfloat(~g1[t1]) - 0.00100000005));
}
