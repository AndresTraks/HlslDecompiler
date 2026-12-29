cbuffer C : register(b0)
{
	uint level;
	uint levelMask;
};

RWStructuredBuffer<uint> data : register(u0);

groupshared uint g0[512];

struct CS_IN
{
	uint sv_groupindex : SV_GroupIndex;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(512, 1, 1)]
void main(CS_IN i)
{
	g0[i.sv_groupindex] = data[i.sv_dispatchthreadid.x];
	GroupMemoryBarrierWithGroupSync();
	bool t0 = (i.sv_dispatchthreadid.x & levelMask) != 0;
	[loop]
	for (uint j = level >> 1; j > 0; j >>= 1) {
		uint t2 = t0 == (g0[j | i.sv_groupindex] >= g0[i.sv_groupindex & ~j]) ? g0[j ^ i.sv_groupindex] : g0[i.sv_groupindex];
		GroupMemoryBarrierWithGroupSync();
		g0[i.sv_groupindex] = t2;
		GroupMemoryBarrierWithGroupSync();
	}
	data[i.sv_dispatchthreadid.x] = g0[i.sv_groupindex];
}
