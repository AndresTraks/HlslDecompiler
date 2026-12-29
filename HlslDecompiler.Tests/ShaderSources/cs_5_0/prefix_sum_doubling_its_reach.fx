StructuredBuffer<uint> input : register(t0);
RWStructuredBuffer<uint> output : register(u0);

groupshared uint g0[256];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(256, 1, 1)]
void main(CS_IN i)
{
	uint t0 = input[i.sv_dispatchthreadid.x];
	g0[i.sv_groupindex] = t0;
	[unroll]
	for (int k = 1; k <= 64; k <<= 1) {
		GroupMemoryBarrierWithGroupSync();
		t0 += i.sv_groupindex >= k ? g0[i.sv_groupindex - k] : 0;
		GroupMemoryBarrierWithGroupSync();
		g0[i.sv_groupindex] = t0;
	}
	GroupMemoryBarrierWithGroupSync();
	output[i.sv_dispatchthreadid.x] = t0 + (i.sv_groupindex >= 128 ? g0[i.sv_groupindex - 128] : 0);
}
