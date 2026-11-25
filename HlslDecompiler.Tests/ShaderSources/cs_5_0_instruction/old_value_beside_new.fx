cbuffer c : register(b0)
{
	uint a;
	uint b;
	int k;
};

StructuredBuffer<uint2> ids : register(t0);
StructuredBuffer<float> s : register(t1);
RWStructuredBuffer<float2> o : register(u0);
RWStructuredBuffer<uint> o2 : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	int2 r3;
	r0.x = ids[sv_dispatchthreadid.x].y;
	r0.yzw = sv_dispatchthreadid.xxx + int3(1, 2, 3);
	r0.y = ids[r0.y].x;
	r0.z = ids[r0.z].x;
	r0.w = ids[r0.w].y;
	r1.x = (sv_dispatchthreadid.x < a) ? -1 : 0;
	if (r1.x != 0) {
		r1.x = ids[sv_dispatchthreadid.x].x;
		r1.y = r0.x + b;
	} else {
		r1.xy = int2(0, 0);
	}
	r1.z = (r1.x == 3) ? -1 : 0;
	if (r1.z != 0) {
		r1.zw = int2(1065353216, 1065353216);
	} else {
		r2.x = ((uint)r0.x < (uint)r1.x) ? -1 : 0;
		if (r2.x != 0) {
			r1.z = asint(s[r1.x]);
			r1.w = asint(s[r1.y]);
		} else {
			r1.x = r0.x + -(r1.x);
			r2.x = 3 * r1.y + -6;
			r2.y = asint((float)r2.x);
			r2.z = r1.x * -12;
			r2.x = r2.x * r2.x + r2.z;
			r2.x = asint((float)(uint)r2.x);
			r2.x = asint(sqrt(asfloat(r2.x)));
			r2.x = asint(-(asfloat(r2.x)) + asfloat(r2.y));
			r2.x = asint(asfloat(r2.x) + 0.00100000005);
			r2.x = asint(asfloat(r2.x) * 0.166666672 + 1);
			r2.x = (uint)asfloat(r2.x);
			r1.y = r1.y + -(r2.x);
			r1.y = r1.y + -1;
			r2.y = r2.x + -1;
			r2.y = r1.y * r2.y;
			r1.x = r2.y * -3 + r1.x;
			r2.y = -(r2.x) + r1.y;
			r2.z = r2.y * 3;
			r2.z = ((uint)r1.x < (uint)r2.z) ? -1 : 0;
			if (r2.z != 0) {
				r2.z = (k == 1) ? -1 : 0;
				r2.w = (uint)r1.x / (uint)r2.y;
				r1.x = -(r2.w) * r2.y + r1.x;
				r1.x = r2.x + r1.x;
				r2.y = (r2.x >= k) ? -1 : 0;
				r3.x = k << 1;
				r3.y = -(r2.x) + r3.x;
				r3.y = r2.z + r3.y;
				r2.y = (r2.y != 0) ? r3.y : r2.x;
				r2.w = r2.w & 1;
				r2.x = -(r1.x) + r2.x;
				r1.y = r1.y + r2.x;
				r1.x = (r2.w != 0) ? r1.x : r1.y;
				r1.y = (r1.x >= k) ? -1 : 0;
				r2.x = -(r1.x) + r3.x;
				r2.x = r2.z + r2.x;
				r1.x = (r1.y != 0) ? r2.x : r1.x;
				r1.z = asint(s[r2.y]);
				r1.w = asint(s[r1.x]);
			} else {
				r1.zw = int2(1056964608, 1056964608);
			}
		}
	}
	o[sv_dispatchthreadid.x] = asfloat(r1.zw);
	r0.x = r0.y * r0.z + r0.x;
	r0.x = r0.w + r0.x;
	o2[sv_dispatchthreadid.x] = r0.x;
}
