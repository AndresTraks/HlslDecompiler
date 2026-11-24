float bias;

Texture2D<float> heights;
RWStructuredBuffer<float> results : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	r0.xy = sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0.x = asint(heights.Load(r0.xyz).x);
	r0.x = asint(asfloat(r0.x) + -(bias));
	r0.y = (asfloat(r0.x) < 1) ? -1 : 0;
	r0.z = (asfloat(r0.x) == 0) ? -1 : 0;
	r0.x = asint(asfloat(r0.x) * 0.25);
	r0.y = (r0.y != 0) ? r0.z : 1056964608;
	r0.x = r0.y & r0.x;
	r0.x = asint(asfloat(r0.y) + asfloat(r0.x));
	results[sv_dispatchthreadid.x] = asfloat(r0.x);
}
