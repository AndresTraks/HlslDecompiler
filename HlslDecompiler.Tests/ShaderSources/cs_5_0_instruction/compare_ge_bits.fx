float threshold;

Texture2D<float> heights;
RWStructuredBuffer<uint> packed : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	r0.xy = sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0.x = asint(heights.Load(r0.xyz).x);
	r1 = sv_dispatchthreadid.xyxy + int4(0, 1, 1, 0);
	r2.xy = r1.zw;
	r2.zw = int2(0, 0);
	r0.y = asint(heights.Load(r2.xyz).x);
	r1.zw = int2(0, 0);
	r0.z = asint(heights.Load(r1.xyz).x);
	r0.yz = asint(-(asfloat(r0.yz)) + asfloat(r0.xx));
	r0.y = (abs(asfloat(r0.y)) >= abs(asfloat(r0.z))) ? -1 : 0;
	r0.z = sv_dispatchthreadid.y << 8;
	r0.z = (r0.z & ~1) | (r0.y & 1);
	packed[sv_dispatchthreadid.x] = r0.z;
	r0.x = (threshold < asfloat(r0.x)) ? -1 : 0;
	if (r0.x != 0) {
		r0.x = sv_dispatchthreadid.x + 64;
		r0.y = r0.y & 2;
		r0.y = r0.y | sv_dispatchthreadid.x;
		packed[r0.x] = r0.y;
	}
}
