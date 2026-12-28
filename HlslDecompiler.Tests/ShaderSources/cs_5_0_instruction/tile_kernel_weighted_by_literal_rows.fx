Texture2D src;
RWTexture2D<float4> dst : register(u0);

groupshared float g0[10][40];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	int2 r2;
	float4 r3;
	float4 r4;
	r0.xy = i.sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0 = asint(src.Load(r0.xyz));
	r1.x = i.sv_groupthreadid.x << 4;
	r1.yz = r1.xx + int2(16, 32);
	r2 = i.sv_groupthreadid.yy + int2(1, 2);
	g0[r2.x][(uint)(r1.y).x / 4 + 0] = (asfloat(r0)).x;
	g0[r2.x][(uint)(r1.y).x / 4 + 1] = (asfloat(r0)).y;
	g0[r2.x][(uint)(r1.y).x / 4 + 2] = (asfloat(r0)).z;
	g0[r2.x][(uint)(r1.y).x / 4 + 3] = (asfloat(r0)).w;
	GroupMemoryBarrierWithGroupSync();
	r0 = asint(float4(g0[i.sv_groupthreadid.y][(uint)(r1.y).x / 4 + 0], g0[i.sv_groupthreadid.y][(uint)(r1.y).x / 4 + 1], g0[i.sv_groupthreadid.y][(uint)(r1.y).x / 4 + 2], g0[i.sv_groupthreadid.y][(uint)(r1.y).x / 4 + 3]));
	r0 = asint(asfloat(r0) * float4(0.125, 0.125, 0.125, 0.125));
	r3 = float4(g0[i.sv_groupthreadid.y][(uint)(r1.x).x / 4 + 0], g0[i.sv_groupthreadid.y][(uint)(r1.x).x / 4 + 1], g0[i.sv_groupthreadid.y][(uint)(r1.x).x / 4 + 2], g0[i.sv_groupthreadid.y][(uint)(r1.x).x / 4 + 3]);
	r0 = asint(r3 * float4(0.0625, 0.0625, 0.0625, 0.0625) + asfloat(r0));
	r3 = float4(g0[i.sv_groupthreadid.y][(uint)(r1.z).x / 4 + 0], g0[i.sv_groupthreadid.y][(uint)(r1.z).x / 4 + 1], g0[i.sv_groupthreadid.y][(uint)(r1.z).x / 4 + 2], g0[i.sv_groupthreadid.y][(uint)(r1.z).x / 4 + 3]);
	r0 = asint(r3 * float4(0.0625, 0.0625, 0.0625, 0.0625) + asfloat(r0));
	r3 = float4(g0[r2.x][(uint)(r1.x).x / 4 + 0], g0[r2.x][(uint)(r1.x).x / 4 + 1], g0[r2.x][(uint)(r1.x).x / 4 + 2], g0[r2.x][(uint)(r1.x).x / 4 + 3]);
	r4 = float4(g0[r2.y][(uint)(r1.x).x / 4 + 0], g0[r2.y][(uint)(r1.x).x / 4 + 1], g0[r2.y][(uint)(r1.x).x / 4 + 2], g0[r2.y][(uint)(r1.x).x / 4 + 3]);
	r0 = asint(r3 * float4(0.125, 0.125, 0.125, 0.125) + asfloat(r0));
	r3 = float4(g0[r2.x][(uint)(r1.y).x / 4 + 0], g0[r2.x][(uint)(r1.y).x / 4 + 1], g0[r2.x][(uint)(r1.y).x / 4 + 2], g0[r2.x][(uint)(r1.y).x / 4 + 3]);
	r0 = asint(r3 * float4(0.25, 0.25, 0.25, 0.25) + asfloat(r0));
	r3 = float4(g0[r2.x][(uint)(r1.z).x / 4 + 0], g0[r2.x][(uint)(r1.z).x / 4 + 1], g0[r2.x][(uint)(r1.z).x / 4 + 2], g0[r2.x][(uint)(r1.z).x / 4 + 3]);
	r0 = asint(r3 * float4(0.125, 0.125, 0.125, 0.125) + asfloat(r0));
	r0 = asint(r4 * float4(0.0625, 0.0625, 0.0625, 0.0625) + asfloat(r0));
	r3 = float4(g0[r2.y][(uint)(r1.y).x / 4 + 0], g0[r2.y][(uint)(r1.y).x / 4 + 1], g0[r2.y][(uint)(r1.y).x / 4 + 2], g0[r2.y][(uint)(r1.y).x / 4 + 3]);
	r1 = asint(float4(g0[r2.y][(uint)(r1.z).x / 4 + 0], g0[r2.y][(uint)(r1.z).x / 4 + 1], g0[r2.y][(uint)(r1.z).x / 4 + 2], g0[r2.y][(uint)(r1.z).x / 4 + 3]));
	r0 = asint(r3 * float4(0.125, 0.125, 0.125, 0.125) + asfloat(r0));
	r0 = asint(asfloat(r1) * float4(0.0625, 0.0625, 0.0625, 0.0625) + asfloat(r0));
	dst[i.sv_dispatchthreadid.xy] = asfloat(r0);
}
