int radius;

Texture2D src;
RWTexture2D<float4> o : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	float4 r3;
	int3 r4;
	float4 r5;
	float4 r6;
	float4 r7;
	r0.xy = sv_dispatchthreadid.xy;
	r0.zw = int2(0, 0);
	r0 = asint(src.Load(r0.xyz));
	r1.x = -radius;
	r2.zw = int2(0, 0);
	r3 = float4(0, 0, 0, 0);
	r1.y = 0;
	r4.y = r1.x;
	while (true) {
		r1.z = (radius < r4.y) ? -1 : 0;
		if (r1.z != 0) break;
		r1.z = r4.y * -(r4.y);
		r5 = r3;
		r1.w = r1.y;
		r4.x = r1.x;
		while (true) {
			r4.z = (radius < r4.x) ? -1 : 0;
			if (r4.z != 0) break;
			r2.xy = r4.xy + sv_dispatchthreadid.xy;
			r6 = src.Load(r2.xyz);
			r7 = -(asfloat(r0)) + r6;
			r2.x = asint(dot(r7, r7));
			r2.x = asint(asfloat(r2.x) * -14.4269505);
			r2.x = asint(exp2(asfloat(r2.x)));
			r2.y = -(r4.x) * r4.x + r1.z;
			r2.y = asint((float)r2.y);
			r2.y = asint(asfloat(r2.y) * 0.144269511);
			r2.y = asint(exp2(asfloat(r2.y)));
			r4.z = asint(asfloat(r2.y) * asfloat(r2.x));
			r5 = r6 * asfloat(r4.z) + r5;
			r1.w = asint(asfloat(r2.x) * asfloat(r2.y) + asfloat(r1.w));
			r4.x = r4.x + 1;
		}
		r3 = r5;
		r1.y = r1.w;
		r4.y = r4.y + 1;
	}
	r0 = asint(r3 / asfloat(r1.y));
	o[sv_dispatchthreadid.xy] = asfloat(r0);
}
