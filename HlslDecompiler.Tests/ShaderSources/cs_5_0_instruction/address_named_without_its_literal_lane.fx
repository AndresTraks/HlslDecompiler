Texture2D src;
RWTexture2D<float4> dst : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	uint2 dimensions0;
	src.GetDimensions(dimensions0.x, dimensions0.y);
	r0.xy = dimensions0.xy;
	r0.xy = (uint2)r0.xy >> uint2(1, 1);
	r0.xy = (sv_dispatchthreadid.xy >= (uint2)r0.xy) ? -1 : 0;
	r0.x = r0.y | r0.x;
	if (r0.x != 0) {
		return;
	}
	r0.xy = sv_dispatchthreadid.xy << int2(1, 1);
	r0.zw = int2(0, 0);
	r0 = asint(src.Load(r0.xyz));
	r1 = sv_dispatchthreadid.xyxy * int4(2, 2, 2, 2) + int4(0, 1, 1, 0);
	r2.xy = r1.zw;
	r2.zw = int2(0, 0);
	r2 = asint(src.Load(r2.xyz));
	r0 = asint(asfloat(r0) + asfloat(r2));
	r1.zw = int2(0, 0);
	r1 = asint(src.Load(r1.xyz));
	r0 = asint(asfloat(r0) + asfloat(r1));
	r1.xy = sv_dispatchthreadid.xy * int2(2, 2) + int2(1, 1);
	r1.zw = int2(0, 0);
	r1 = asint(src.Load(r1.xyz));
	r0 = asint(asfloat(r0) + asfloat(r1));
	r0 = asint(asfloat(r0) * float4(0.25, 0.25, 0.25, 0.25));
	dst[sv_dispatchthreadid.xy] = asfloat(r0);
}
