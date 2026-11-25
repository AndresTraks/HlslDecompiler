StructuredBuffer<uint4> i : register(t0);
RWStructuredBuffer<uint4> o : register(u0);

struct G0Element
{
	float4 m0;
	float4 m4;
};

groupshared G0Element g0[64];

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	int4 r0;
	int4 r1;
	int4 r2;
	int3 r3;
	r0 = i[sv_groupindex.x];
	r1.xy = sv_groupindex.xx + int2(64, 128);
	r2 = i[r1.x];
	r1.x = i[r1.y].x;
	r1.x = r1.x & 7;
	r1.y = ((uint)r1.x < 6) ? -1 : 0;
	if (r1.y != 0) {
		r0 = r0 & int4(-4, -4, -4, -4);
		r2 = r2 | int4(3, 3, 3, 3);
		r1.yzw = -(r0.xyz) + r2.xyz;
		r1.x = ((uint)r1.x < 3) ? -1 : 0;
		if (r1.x != 0) {
			r1.x = sv_groupindex.x + 192;
			r3 = i[r1.x].xyz;
			r3 = -(r0.xyz) + r3.xyz;
			r3.xy = r1.yz * r3.xy;
			r1.x = r3.y + r3.x;
			r1.x = r1.w * r3.z + r1.x;
			r3.x = (0 < r1.x) ? -1 : 0;
			r1.x = asint((float)r1.x);
			r1.x = asint(asfloat(r1.x) * 63.4999886);
			r1.x = (uint)asfloat(r1.x);
			r3.yz = r1.yz * r1.yz;
			r3.y = r3.z + r3.y;
			r3.y = r1.w * r1.w + r3.y;
			r3.y = r3.y << 5;
			r1.x = ((uint)r3.y < (uint)r1.x) ? -1 : 0;
			r1.x = r1.x & r3.x;
			int4 swapped0 = r2;
			r2 = (r1.x != 0) ? r0 : swapped0;
			r0 = (r1.x != 0) ? swapped0 : r0;
		} else {
			r1.x = sv_groupindex.x + 192;
			r3 = i[r1.x].xyz;
			r3 = -(r0.xyz) + r3.xyz;
			r3.xy = r1.yz * r3.xy;
			r1.x = r3.y + r3.x;
			r1.x = r1.w * r3.z + r1.x;
			r3.x = (0 < r1.x) ? -1 : 0;
			r1.x = asint((float)r1.x);
			r1.x = asint(asfloat(r1.x) * 63.4999886);
			r1.x = (uint)asfloat(r1.x);
			r1.yz = r1.yz * r1.yz;
			r1.y = r1.z + r1.y;
			r1.y = r1.w * r1.w + r1.y;
			r1.y = r1.y << 5;
			r1.x = ((uint)r1.y < (uint)r1.x) ? -1 : 0;
			r1.x = r1.x & r3.x;
			int3 swapped1 = r2.xyz;
			r2.xyz = (r1.xxx != 0) ? r0.xyz : swapped1;
			r0.xyz = (r1.xxx != 0) ? swapped1 : r0.xyz;
		}
	}
	g0[sv_groupindex.x].m0 = asfloat(r0);
	g0[sv_groupindex.x].m4 = asfloat(r2);
	GroupMemoryBarrierWithGroupSync();
	r0.x = sv_groupindex.x ^ 1;
	r1 = asint(g0[r0.x].m0);
	r1 = r1 * int4(3, 3, 3, 3);
	r0 = asint(g0[r0.x].m4);
	r0 = r0 ^ r1;
	o[sv_groupindex.x] = r0;
}
