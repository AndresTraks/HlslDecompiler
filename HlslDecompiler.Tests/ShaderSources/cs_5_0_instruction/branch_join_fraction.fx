float2 rcpSize;

static const float4 icb[7] =
{
	float4(1, 0, 0, 0),
	float4(1.5, 0, 0, 0),
	float4(2, 0, 0, 0),
	float4(3, 0, 0, 0),
	float4(4, 0, 0, 0),
	float4(8, 0, 0, 0),
	float4(12, 0, 0, 0),
};

SamplerState smp;
Texture2D<float> src;
RWTexture2D<float3> dst : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int3 r1;
	r0.xy = asint((float2)(uint2)sv_dispatchthreadid.xy);
	r0.xy = asint(asfloat(r0.xy) + float2(0.5, 0.5));
	r1.y = 0;
	r0.zw = int2(0, 0);
	while (true) {
		r1.z = ((uint)r0.w >= 7) ? -1 : 0;
		if (r1.z != 0) break;
		r1.x = asint(rcpSize.x * icb[r0.w].x);
		r1.xz = asint(asfloat(r0.xy) * rcpSize.xy + asfloat(r1.xy));
		r1.x = asint(src.SampleLevel(smp, asfloat(r1.xz), 0).x);
		r0.z = asint(max(asfloat(r0.z), asfloat(r1.x)));
		r0.w = r0.w + 1;
	}
	r0.x = (0.00999999978 < asfloat(r0.z)) ? -1 : 0;
	if (r0.x != 0) {
		r1.x = asint(asfloat(r0.z) + asfloat(r0.z));
		r1.y = asint(-(asfloat(r0.z)) * 2 + 1);
		r1.z = 0;
	} else {
		r1 = int3(0, 0, 1048576000);
	}
	dst[sv_dispatchthreadid.xy] = asfloat(r1.xyzx);
}
