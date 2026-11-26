cbuffer C : register(b0)
{
	float2 Step;
};

static const float4 icb[8] =
{
	float4(1, 0, 0, 0),
	float4(1.5, 0, 0, 0),
	float4(2, 0, 0, 0),
	float4(3, 0, 0, 0),
	float4(5, 0, 0, 0),
	float4(8, 0, 0, 0),
	float4(12, 0, 0, 0),
	float4(22.5, 0, 0, 0),
};

SamplerState S;
Texture2D<float> Luma;
Buffer<uint> Work;
Texture2D<float3> Src;
Buffer<float3> Queue;
RWTexture2D<float3> Out : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	int3 r4;
	float2 r5;
	int4 r6;
	r0.x = Work.Load(sv_dispatchthreadid.x).x;
	r0.yz = (uint2)r0.xx >> uint2(8, 20);
	r1.yz = r0.yz & int2(4095, 4095);
	r0.yz = r0.xx & int2(254, 1);
	r2.xy = asint((float2)(uint2)r0.yz);
	r0.y = asint(asfloat(r2.x) * 0.00196850393);
	r0.x = (0 & ~(1 << 1)) | ((r0.x << 1) & (1 << 1));
	r1.x = r1.y + r0.x;
	r3.xy = r1.xz + int2(-1, 0);
	r3.zw = int2(0, 0);
	r0.x = asint(Luma.Load(r3.xyz).x);
	r0.zw = asint((float2)(uint2)r1.yz);
	r2.z = 1056964608;
	r0.zw = asint(asfloat(r0.zw) + asfloat(r2.yz));
	r1.w = 0;
	r1.x = asint(Luma.Load(r1.yzw).x);
	r2.x = asint(asfloat(r0.x) + asfloat(r1.x));
	r0.x = asint(asfloat(r0.x) + -(asfloat(r1.x)));
	r1.x = (0 < asfloat(r0.x)) ? -1 : 0;
	r2.y = (asfloat(r0.x) < 0) ? -1 : 0;
	r1.x = -(r1.x) + r2.y;
	r1.x = asint((float)r1.x);
	r0.x = asint(abs(asfloat(r0.x)) * 0.25);
	r3.x = 0;
	r3.y = asint(Step.y);
	r4.xy = int2(1102315520, 0);
	r5 = float2(22.5, 0);
	r2.y = 0;
	while (true) {
		r2.z = ((uint)r2.y >= 7) ? -1 : 0;
		if (r2.z != 0) break;
		r2.zw = asint(asfloat(r3.xy) * icb[r2.y].xx);
		r3.zw = asint(asfloat(r0.zw) * Step.xy + -(asfloat(r2.zw)));
		r3.z = asint(Luma.SampleLevel(S, asfloat(r3.zw), 0).x);
		r3.z = asint(-(asfloat(r2.x)) * 0.5 + asfloat(r3.z));
		r3.w = (abs(asfloat(r3.z)) >= asfloat(r0.x)) ? -1 : 0;
		r4.z = (icb[r2.y].x < asfloat(r4.x)) ? -1 : 0;
		r3.w = r3.w & r4.z;
		r4.z = (0 < asfloat(r3.z)) ? -1 : 0;
		r3.z = (asfloat(r3.z) < 0) ? -1 : 0;
		r3.z = -(r4.z) + r3.z;
		r3.z = asint((float)r3.z);
		r6.y = (asfloat(r1.x) == asfloat(r3.z)) ? -1 : 0;
		r6.xz = asint(icb[r2.y].xx);
		r4.xy = (r3.ww != 0) ? r6.xy : r4.xy;
		r2.zw = asint(asfloat(r0.zw) * Step.xy + asfloat(r2.zw));
		r2.z = asint(Luma.SampleLevel(S, asfloat(r2.zw), 0).x);
		r2.z = asint(-(asfloat(r2.x)) * 0.5 + asfloat(r2.z));
		r2.w = (abs(asfloat(r2.z)) >= asfloat(r0.x)) ? -1 : 0;
		r3.z = (icb[r2.y].x < r5.x) ? -1 : 0;
		r2.w = r2.w & r3.z;
		r3.z = (0 < asfloat(r2.z)) ? -1 : 0;
		r2.z = (asfloat(r2.z) < 0) ? -1 : 0;
		r2.z = -(r3.z) + r2.z;
		r2.z = asint((float)r2.z);
		r6.w = (asfloat(r1.x) == asfloat(r2.z)) ? -1 : 0;
		r5 = (r2.ww != 0) ? asfloat(r6.zw) : r5.xy;
		r2.y = r2.y + 1;
	}
	r0.x = asint(min(asfloat(r4.x), r5.x));
	r0.z = asint(asfloat(r4.x) + r5.x);
	r0.x = asint(asfloat(r0.x) / asfloat(r0.z));
	r0.x = asint(-(asfloat(r0.x)) + 0.5);
	r0.z = (asfloat(r4.x) < r5.x) ? -1 : 0;
	r0.z = (r0.z != 0) ? r4.y : asint(r5.y);
	r0.x = r0.x & r0.z;
	r0.x = asint(max(asfloat(r0.x), asfloat(r0.y)));
	r0.y = (0.00999999978 < asfloat(r0.x)) ? -1 : 0;
	if (r0.y != 0) {
		r0.yzw = asint(Src.Load(r1.yzw).xyz);
		r2.xyz = asint(Queue.Load(sv_dispatchthreadid.x).xyz);
		r2 = asint(-(asfloat(r0.yzwy)) + asfloat(r2.xyzx));
		r0 = asint(asfloat(r0.x) * asfloat(r2) + asfloat(r0.yzwy));
		Out[r1.yz] = asfloat(r0);
	}
}
