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
	uint2 t0 = i[sv_groupindex + 64].zw;
	uint4 t1 = i[sv_groupindex];
	uint2 t2 = i[sv_groupindex + 64].yx;
	int4 t3 = int4(t2.yx, t0) - t1;
	uint2 t4 = dot(t3.yxzw, t3.yxzw) > 7 ? t1.xy : t2.yx;
	g0[sv_groupindex].m4.yzw = i[sv_groupindex + 128].x > 5 ? dot(t3.yxzw, t3.yxzw) > 7 ? int3(t2.yx, t0.x) : t1.xyz : t1.xyz;
	g0[sv_groupindex].m8 = i[sv_groupindex + 128].x > 5 ? dot(t3, t3) > 7 ? t0.y : t1.w : t1.w;
	g0[sv_groupindex].m0 = i[sv_groupindex + 128].x > 5 ? int4(t4, dot(t3.yxzw, t3.yxzw) > 7 ? t1.zw : t0) : int4(t2.yx, t0);
	GroupMemoryBarrierWithGroupSync();
	uint4 t5 = uint4(g0[sv_groupindex ^ 1].m4.y, g0[sv_groupindex ^ 1].m4.z, g0[sv_groupindex ^ 1].m4.w, g0[sv_groupindex ^ 1].m8);
	o[sv_groupindex] = (t5 ^ 3 * g0[sv_groupindex ^ 2].m0) ^ asint(3 * f[sv_groupindex] + 1);
}
