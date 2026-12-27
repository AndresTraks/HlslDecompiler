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
	int4 r0;
	int2 r1;
	r0.x = i.sv_groupindex.x << 2;
	r0.y = counts[i.sv_dispatchthreadid.x];
	g0[0][(uint)(r0.x).x / 4 + 0] = r0.y;
	GroupMemoryBarrierWithGroupSync();
	r0.zw = int2(0, 1);
	while (true) {
		r1.x = ((uint)r0.w >= 128) ? -1 : 0;
		if (r1.x != 0) break;
		r1.x = g0[r0.z][(uint)(r0.x).x / 4 + 0];
		r1.y = (i.sv_groupindex.x >= (uint)r0.w) ? -1 : 0;
		if (r1.y != 0) {
			r1.y = -(r0.w) + i.sv_groupindex.x;
			r1.y = r1.y << 2;
			r1.y = g0[r0.z][(uint)(r1.y).x / 4 + 0];
			r1.x = r1.y + r1.x;
		}
		r0.z = -(r0.z) + 1;
		g0[r0.z][(uint)(r0.x).x / 4 + 0] = r1.x;
		GroupMemoryBarrierWithGroupSync();
		r0.w = r0.w << 1;
	}
	r0.x = g0[1][(uint)(r0.x).x / 4 + 0];
	r0.x = -(r0.y) + r0.x;
	offsets[i.sv_dispatchthreadid.x] = r0.x;
}
