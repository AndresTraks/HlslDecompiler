cbuffer cb : register(b0)
{
	float4 w[5];
};

Texture2D src;
RWTexture2D<float4> dst : register(u0);

groupshared float4 g0[68];

struct CS_IN
{
	uint3 sv_groupthreadid : SV_GroupThreadID;
	uint3 sv_dispatchthreadid : SV_DispatchThreadID;
};

[numthreads(1, 64, 1)]
void main(CS_IN i)
{
	int4 r0;
	int4 r1;
	float4 r2;
	r0.x = (int)i.sv_dispatchthreadid.y + -2;
	r0.y = i.sv_dispatchthreadid.x;
	r0.z = 0;
	r1 = asint(src.Load(r0.yxz));
	g0[i.sv_groupthreadid.y] = asfloat(r1);
	r0.x = (i.sv_groupthreadid.y < 4) ? -1 : 0;
	if (r0.x != 0) {
		r0.x = i.sv_groupthreadid.y + 64;
		r0.w = i.sv_dispatchthreadid.y + 62;
		r1 = asint(src.Load(r0.ywz));
		g0[r0.x] = asfloat(r1);
	}
	GroupMemoryBarrierWithGroupSync();
	r0 = asint(g0[i.sv_groupthreadid.y]);
	r1 = i.sv_groupthreadid.y + int4(1, 2, 3, 4);
	r2 = g0[r1.x];
	r2 = r2 * w[1].x;
	r0 = asint(asfloat(r0) * w[0].x + r2);
	r2 = g0[r1.y];
	r0 = asint(r2 * w[2].x + asfloat(r0));
	r2 = g0[r1.z];
	r0 = asint(r2 * w[3].x + asfloat(r0));
	r1 = asint(g0[r1.w]);
	r0 = asint(asfloat(r1) * w[4].x + asfloat(r0));
	dst[i.sv_dispatchthreadid.xy] = asfloat(r0);
}
