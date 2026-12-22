cbuffer C : register(b0)
{
	uint2 size;
};

Texture2D src;
RWTexture2D<float4> dst : register(u0);

groupshared float g0[18][72];

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(64, 1, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	int3 r2;
	int r3;
	int4 r4;
	r0.xy = i.sv_groupid.xy << int2(4, 4);
	r0.xy = r0.xy + int2(-1, -1);
	r0.zw = (int2)size.xy + int2(-1, -1);
	r1.zw = int2(0, 0);
	r2.x = i.sv_groupthreadid.x;
	while (true) {
		r2.y = ((uint)r2.x >= 324) ? -1 : 0;
		if (r2.y != 0) break;
		r3 = (uint)r2.x / 18;
		r4.x = (uint)r2.x % 18;
		r4.y = r3.x;
		r2.yz = r0.xy + r4.xy;
		r2.yz = max(r2.yz, int2(0, 0));
		r1.xy = min(r0.zw, r2.yz);
		r2.y = r4.x << 4;
		r4 = asint(src.Load(r1.xyz));
		g0[r3.x][(uint)(r2.y).x / 4 + 0] = (asfloat(r4)).x;
		g0[r3.x][(uint)(r2.y).x / 4 + 1] = (asfloat(r4)).y;
		g0[r3.x][(uint)(r2.y).x / 4 + 2] = (asfloat(r4)).z;
		g0[r3.x][(uint)(r2.y).x / 4 + 3] = (asfloat(r4)).w;
		r2.x = r2.x + 64;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = i.sv_groupthreadid.x << 4;
	r0 = asint(float4(g0[0][(uint)(r0.x).x / 4 + 0], g0[0][(uint)(r0.x).x / 4 + 1], g0[0][(uint)(r0.x).x / 4 + 2], g0[0][(uint)(r0.x).x / 4 + 3]));
	dst[i.sv_groupthreadid.xy] = asfloat(r0);
}
