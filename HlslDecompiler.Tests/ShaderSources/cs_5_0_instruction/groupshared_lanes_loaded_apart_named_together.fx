cbuffer C : register(b0)
{
	float bloomStrength;
};

RWTexture2D<float4> dst : register(u0);

groupshared float g0[18][72];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(16, 16, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	int4 r2;
	float3 r3;
	int2 r4;
	r0.x = i.sv_groupthreadid.x << 4;
	r1 = asint((float4)(uint4)i.sv_dispatchthreadid.xyxy);
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 0] = (asfloat(r1)).x;
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 1] = (asfloat(r1)).y;
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 2] = (asfloat(r1)).z;
	g0[i.sv_groupthreadid.y][(uint)(r0.x).x / 4 + 3] = (asfloat(r1)).w;
	GroupMemoryBarrierWithGroupSync();
	r0.yzw = int3(0, 0, 0);
	r1.x = 0;
	while (true) {
		r1.y = (r1.x >= 3) ? -1 : 0;
		if (r1.y != 0) break;
		r1.y = r1.x + i.sv_groupthreadid.y;
		r2.xyz = r0.yzw;
		r1.z = 0;
		while (true) {
			r1.w = (r1.z >= 3) ? -1 : 0;
			if (r1.w != 0) break;
			r1.w = r1.z + i.sv_groupthreadid.x;
			r2.w = r1.w << 4;
			r3.x = g0[r1.y][(uint)(r2.w).x / 4 + 0];
			r4 = r1.ww * int2(16, 16) + int2(4, 8);
			r3.y = g0[r1.y][(uint)(r4.x).x / 4 + 0];
			r3.z = g0[r1.y][(uint)(r4.y).x / 4 + 0];
			r2.xyz = asint(asfloat(r2.xyz) + r3.xyz);
			r1.z = r1.z + 1;
		}
		r0.yzw = r2.xyz;
		r1.x = r1.x + 1;
	}
	r1.x = i.sv_groupthreadid.y + 1;
	r0.x = r0.x + 16;
	r1 = asint(float4(g0[r1.x][(uint)(r0.x).x / 4 + 0], g0[r1.x][(uint)(r0.x).x / 4 + 1], g0[r1.x][(uint)(r0.x).x / 4 + 2], g0[r1.x][(uint)(r0.x).x / 4 + 3]));
	r0.xyz = asint(asfloat(r0.yzw) * float3(0.111111112, 0.111111112, 0.111111112) + -(asfloat(r1.xyz)));
	r1.xyz = asint(bloomStrength * asfloat(r0.xyz) + asfloat(r1.xyz));
	dst[i.sv_dispatchthreadid.xy] = asfloat(r1);
}
