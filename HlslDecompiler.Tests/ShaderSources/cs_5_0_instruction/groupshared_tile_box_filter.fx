Texture2D inTex;
RWTexture2D<float4> outTex : register(u0);

groupshared float g0[18][72];

struct CS_IN
{
	uint3 sv_groupid : SV_GroupID;
	uint3 sv_groupthreadid : SV_GroupThreadID;
};

[numthreads(16, 16, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	r0.xy = i.sv_groupid.xy << int2(4, 4);
	r0.xy = r0.xy + int2(-1, -1);
	r0.z = i.sv_groupthreadid.y * 16 + i.sv_groupthreadid.x;
	r1.zw = int2(0, 0);
	r0.w = r0.z;
	while (true) {
		r2.x = ((uint)r0.w >= 324) ? -1 : 0;
		if (r2.x != 0) break;
		r2.x = (uint)r0.w / 18;
		r3.x = (uint)r0.w % 18;
		r2.y = r3.x << 4;
		r3.y = r2.x;
		r1.xy = r0.xy + r3.xy;
		r3 = asint(inTex.Load(r1.xyz));
		g0[r2.x][(uint)(r2.y).x / 4 + 0] = (asfloat(r3)).x;
		g0[r2.x][(uint)(r2.y).x / 4 + 1] = (asfloat(r3)).y;
		g0[r2.x][(uint)(r2.y).x / 4 + 2] = (asfloat(r3)).z;
		g0[r2.x][(uint)(r2.y).x / 4 + 3] = (asfloat(r3)).w;
		r0.w = r0.w + 256;
	}
	GroupMemoryBarrierWithGroupSync();
	r0.x = i.sv_groupthreadid.x << 4;
	r1 = asint(float4(g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 0], g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 1], g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 2], g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 3]));
	r0.yz = r0.xx + int2(16, 32);
	r2 = asint(float4(g0[i.sv_groupthreadid.y][(uint)(r0.y).x / 4 + 0], g0[i.sv_groupthreadid.y][(uint)(r0.y).x / 4 + 1], g0[i.sv_groupthreadid.y][(uint)(r0.y).x / 4 + 2], g0[i.sv_groupthreadid.y][(uint)(r0.y).x / 4 + 3]));
	r1 = asint(asfloat(r1) + asfloat(r2));
	r2 = asint(float4(g0[i.sv_groupthreadid.y][(uint)(r0.z).x / 4 + 0], g0[i.sv_groupthreadid.y][(uint)(r0.z).x / 4 + 1], g0[i.sv_groupthreadid.y][(uint)(r0.z).x / 4 + 2], g0[i.sv_groupthreadid.y][(uint)(r0.z).x / 4 + 3]));
	r1 = asint(asfloat(r1) + asfloat(r2));
	r2.xy = i.sv_groupthreadid.yy + int2(1, 2);
	r3 = asint(float4(g0[r2.x][(uint)(r0.x).x / 4 + 0], g0[r2.x][(uint)(r0.x).x / 4 + 1], g0[r2.x][(uint)(r0.x).x / 4 + 2], g0[r2.x][(uint)(r0.x).x / 4 + 3]));
	r1 = asint(asfloat(r1) + asfloat(r3));
	r3 = asint(float4(g0[r2.x][(uint)(r0.y).x / 4 + 0], g0[r2.x][(uint)(r0.y).x / 4 + 1], g0[r2.x][(uint)(r0.y).x / 4 + 2], g0[r2.x][(uint)(r0.y).x / 4 + 3]));
	r1 = asint(asfloat(r1) + asfloat(r3));
	r3 = asint(float4(g0[r2.x][(uint)(r0.z).x / 4 + 0], g0[r2.x][(uint)(r0.z).x / 4 + 1], g0[r2.x][(uint)(r0.z).x / 4 + 2], g0[r2.x][(uint)(r0.z).x / 4 + 3]));
	r1 = asint(asfloat(r1) + asfloat(r3));
	r3 = asint(float4(g0[r2.y][(uint)(r0.x).x / 4 + 0], g0[r2.y][(uint)(r0.x).x / 4 + 1], g0[r2.y][(uint)(r0.x).x / 4 + 2], g0[r2.y][(uint)(r0.x).x / 4 + 3]));
	r1 = asint(asfloat(r1) + asfloat(r3));
	r3 = asint(float4(g0[r2.y][(uint)(r0.y).x / 4 + 0], g0[r2.y][(uint)(r0.y).x / 4 + 1], g0[r2.y][(uint)(r0.y).x / 4 + 2], g0[r2.y][(uint)(r0.y).x / 4 + 3]));
	r1 = asint(asfloat(r1) + asfloat(r3));
	r0 = asint(float4(g0[r2.y][(uint)(r0.z).x / 4 + 0], g0[r2.y][(uint)(r0.z).x / 4 + 1], g0[r2.y][(uint)(r0.z).x / 4 + 2], g0[r2.y][(uint)(r0.z).x / 4 + 3]));
	r0 = asint(asfloat(r0) + asfloat(r1));
	r1 = i.sv_groupid.xyyy * int4(16, 16, 16, 16) + i.sv_groupthreadid.xyyy;
	r0 = asint(asfloat(r0) * float4(0.111111112, 0.111111112, 0.111111112, 0.111111112));
	outTex[r1.xy] = asfloat(r0);
}
