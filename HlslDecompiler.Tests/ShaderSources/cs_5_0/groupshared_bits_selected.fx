StructuredBuffer<uint4> i : register(t0);
StructuredBuffer<float> f : register(t1);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	uint4 m0;
	uint4 m4;
	uint m8;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 t1 = i[sv_groupindex];
	int2 t2 = i[sv_groupindex + 64].zw - t1.zw;
	uint2 t0 = i[sv_groupindex + 64].yx;
	int2 t3 = t0.yx - t1.xy;
	int2 t4 = dot(int4(t3.yx, t2), int4(t3.yx, t2)) > 7 ? t1.xy : t0.yx;
	uint2 t5 = i[sv_groupindex + 64].zw;
	g0[sv_groupindex].m4.yzw = i[sv_groupindex + 128].x > 5 ? dot(int4(t3.yx, t2), int4(t3.yx, t2)) > 7 ? int3(t0.yx, t5.x) : t1.xyz : t1.xyz;
	g0[sv_groupindex].m8 = i[sv_groupindex + 128].x > 5 ? dot(int4(t3.yx, t2), int4(t3.yx, t2)) > 7 ? t5.y : t1.w : t1.w;
	g0[sv_groupindex].m0 = i[sv_groupindex + 128].x > 5 ? int4(t4, dot(int4(t3.yx, t2), int4(t3.yx, t2)) > 7 ? t1.zw : t5) : int4(t0.yx, t5);
	GroupMemoryBarrierWithGroupSync();
	int4 t6 = int4(g0[sv_groupindex ^ 1].m4.y, g0[sv_groupindex ^ 1].m4.z, g0[sv_groupindex ^ 1].m4.w, g0[sv_groupindex ^ 1].m8);
	o[sv_groupindex] = (t6 ^ 3 * g0[sv_groupindex ^ 2].m0) ^ asint(3 * f[sv_groupindex] + 1);
}
