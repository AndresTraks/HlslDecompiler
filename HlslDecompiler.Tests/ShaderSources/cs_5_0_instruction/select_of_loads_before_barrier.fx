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
	int4 r0;
	int2 r1;
	r0.x = data[i.sv_dispatchthreadid.x];
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.x = (uint)level >> 1;
	r0.y = i.sv_dispatchthreadid.x & levelMask;
	r0.y = (r0.y != 0) ? -1 : 0;
	r0.z = r0.x;
	while (true) {
		r0.w = (0 >= (uint)r0.z) ? -1 : 0;
		if (r0.w != 0) break;
		r0.w = ~r0.z;
		r0.w = r0.w & i.sv_groupindex.x;
		r0.w = g0[r0.w];
		r1.x = r0.z | i.sv_groupindex.x;
		r1.x = g0[r1.x];
		r0.w = ((uint)r1.x >= (uint)r0.w) ? -1 : 0;
		r0.w = (r0.y == r0.w) ? -1 : 0;
		r1.x = r0.z ^ i.sv_groupindex.x;
		r1.x = g0[r1.x];
		r1.y = g0[i.sv_groupindex.x];
		r0.w = (r0.w != 0) ? r1.x : r1.y;
		GroupMemoryBarrierWithGroupSync();
		g0[i.sv_groupindex.x] = r0.w;
		GroupMemoryBarrierWithGroupSync();
		r0.z = (uint)r0.z >> 1;
	}
	r0.x = g0[i.sv_groupindex.x];
	data[i.sv_dispatchthreadid.x] = r0.x;
}
