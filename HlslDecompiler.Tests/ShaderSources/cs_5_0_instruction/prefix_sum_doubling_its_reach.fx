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
	int2 r0;
	int4 r1;
	int4 r2;
	r0.x = input[i.sv_dispatchthreadid.x];
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r1 = (int4)i.sv_groupindex.x + int4(-1, -2, -4, -8);
	r0.y = g0[r1.x];
	GroupMemoryBarrierWithGroupSync();
	r2 = (i.sv_groupindex.x >= uint4(1, 2, 4, 8)) ? -1 : 0;
	r0.y = r0.y & r2.x;
	r0.x = r0.y + r0.x;
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.y = g0[r1.y];
	r0.y = r0.y & r2.y;
	r0.x = r0.y + r0.x;
	GroupMemoryBarrierWithGroupSync();
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.y = g0[r1.z];
	r0.y = r0.y & r2.z;
	r0.x = r0.y + r0.x;
	GroupMemoryBarrierWithGroupSync();
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.y = g0[r1.w];
	r0.y = r0.y & r2.w;
	r0.x = r0.y + r0.x;
	GroupMemoryBarrierWithGroupSync();
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r1 = (int4)i.sv_groupindex.x + int4(-16, -32, -64, -128);
	r0.y = g0[r1.x];
	GroupMemoryBarrierWithGroupSync();
	r2 = (i.sv_groupindex.x >= uint4(16, 32, 64, 128)) ? -1 : 0;
	r0.y = r0.y & r2.x;
	r0.x = r0.y + r0.x;
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.y = g0[r1.y];
	r0.y = r0.y & r2.y;
	r0.x = r0.y + r0.x;
	GroupMemoryBarrierWithGroupSync();
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.y = g0[r1.z];
	r0.y = r0.y & r2.z;
	r0.x = r0.y + r0.x;
	GroupMemoryBarrierWithGroupSync();
	g0[i.sv_groupindex.x] = r0.x;
	GroupMemoryBarrierWithGroupSync();
	r0.y = g0[r1.w];
	r0.y = r0.y & r2.w;
	r0.x = r0.y + r0.x;
	output[i.sv_dispatchthreadid.x] = r0.x;
}
