StructuredBuffer<float> input : register(t0);
RWStructuredBuffer<float> output : register(u0);

groupshared float g0[256];

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(128, 1, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	int2 r2;
	r0.x = i.sv_groupthreadid.x << 1;
	r0.y = i.sv_groupid.x * 256 + r0.x;
	r0.z = asint(input[r0.y]);
	g0[r0.x] = asfloat(r0.z);
	r0.z = i.sv_groupthreadid.x * 2 + 1;
	r0.w = r0.y + 1;
	r1.x = asint(input[r0.w]);
	g0[r0.z] = asfloat(r1.x);
	r1.x = r0.x + 2;
	r1.yz = int2(1, 128);
	while (true) {
		r1.w = (0 >= (uint)r1.z) ? -1 : 0;
		if (r1.w != 0) break;
		GroupMemoryBarrierWithGroupSync();
		r1.w = (i.sv_groupthreadid.x < (uint)r1.z) ? -1 : 0;
		if (r1.w != 0) {
			r1.w = r1.y * r0.z + -1;
			r2.x = r1.y * r1.x + -1;
			r1.w = asint(g0[r1.w]);
			r2.y = asint(g0[r2.x]);
			r1.w = asint(asfloat(r1.w) + asfloat(r2.y));
			g0[r2.x] = asfloat(r1.w);
		}
		r1.y = r1.y << 1;
		r1.z = (uint)r1.z >> 1;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = asint(g0[r0.x]);
	output[r0.y] = asfloat(r0.x);
	r0.x = asint(g0[r0.z]);
	output[r0.w] = asfloat(r0.x);
}
