StructuredBuffer<uint> counts : register(t0);
RWStructuredBuffer<uint> offsets : register(u0);

groupshared uint g0[2][128];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(128, 1, 1)]
void main(CS_IN i)
{
	uint t0 = counts[i.sv_dispatchthreadid.x];
	g0[0][i.sv_groupindex] = t0;
	GroupMemoryBarrierWithGroupSync();
	uint t1 = 0;
	[loop]
	for (uint t2 = 1; t2 < 128; t2 *= 2) {
		uint t3 = g0[t1][i.sv_groupindex];
		if (i.sv_groupindex >= t2) {
			uint t4 = g0[t1][i.sv_groupindex - t2];
			t3 += t4;
		}
		t1 = 1 - t1;
		g0[t1][i.sv_groupindex] = t3;
		GroupMemoryBarrierWithGroupSync();
	}
	offsets[i.sv_dispatchthreadid.x] = g0[1][i.sv_groupindex] - t0;
}
