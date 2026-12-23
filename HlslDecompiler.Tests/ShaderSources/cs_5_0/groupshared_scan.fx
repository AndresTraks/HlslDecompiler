StructuredBuffer<uint> input : register(t0);
RWStructuredBuffer<uint> output : register(u0);

groupshared uint g0[64];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	uint t0 = input[i.sv_dispatchthreadid.x];
	g0[i.sv_groupindex] = t0;
	[unroll]
	for (int k = 1; k <= 16; k <<= 1) {
		GroupMemoryBarrierWithGroupSync();
		if (i.sv_groupindex >= k) {
			t0 += g0[i.sv_groupindex - k];
		}
		GroupMemoryBarrierWithGroupSync();
		g0[i.sv_groupindex] = t0;
	}
	GroupMemoryBarrierWithGroupSync();
	if (i.sv_groupindex >= 32) {
		t0 += g0[i.sv_groupindex - 32];
	}
	output[i.sv_dispatchthreadid.x] = t0;
}
