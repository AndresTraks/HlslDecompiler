StructuredBuffer<float> input : register(t0);
RWStructuredBuffer<float> output : register(u0);

groupshared float g0[128];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(128, 1, 1)]
void main(CS_IN i)
{
	float t0 = input[i.sv_dispatchthreadid.x];
	g0[i.sv_groupindex] = t0;
	GroupMemoryBarrierWithGroupSync();
	[unroll]
	for (int k = 64; k >= 1; k >>= 1) {
		if (i.sv_groupindex < k) {
			g0[i.sv_groupindex] += g0[i.sv_groupindex + k];
		}
		GroupMemoryBarrierWithGroupSync();
	}
	if (i.sv_groupindex == 0) {
		output[i.sv_groupid.x] = g0[0];
	}
}
