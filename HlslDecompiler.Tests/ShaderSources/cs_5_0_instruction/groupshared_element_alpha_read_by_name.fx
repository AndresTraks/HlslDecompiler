cbuffer C : register(b0)
{
	float k;
};

RWTexture2D<float4> dst : register(u0);

groupshared float g0[8][32];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(8, 8, 1)]
void main(CS_IN i)
{
	int4 r0;
	float4 r1;
	r0.x = i.sv_groupthreadid.x << 4;
	r1 = (float4)(uint4)i.sv_dispatchthreadid.xyxy;
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 0] = (r1).x;
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 1] = (r1).y;
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 2] = (r1).z;
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 3] = (r1).w;
	GroupMemoryBarrierWithGroupSync();
	r0.xy = i.sv_groupthreadid.xy + int2(1, 1);
	r0.y = r0.y & 7;
	r0.x = (0 & ~(7 << 4)) | ((r0.x << 4) & (7 << 4));
	r0 = asint(float4(g0[r0.y][(uint)(r0.x).x / 4 + 0], g0[r0.y][(uint)(r0.x).x / 4 + 1], g0[r0.y][(uint)(r0.x).x / 4 + 2], g0[r0.y][(uint)(r0.x).x / 4 + 3]));
	r1.xyz = asfloat(r0.xyz) * asfloat(r0.xyz) + -(asfloat(r0.xyz));
	r0.xyz = asint(r1.xyz * k + asfloat(r0.xyz));
	dst[i.sv_dispatchthreadid.xy] = asfloat(r0);
}
