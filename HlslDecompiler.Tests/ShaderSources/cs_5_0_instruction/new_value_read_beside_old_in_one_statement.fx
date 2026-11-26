cbuffer C : register(b0)
{
	uint k;
};

StructuredBuffer<uint4> b : register(t0);
RWStructuredBuffer<uint4> u : register(u0);

[numthreads(1, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int r2;
	if (k != 0) {
		r0 = b[sv_dispatchthreadid.x].xwyz;
	} else {
		r0 = int4(0, 0, 0, 0);
	}
	r1.x = sv_dispatchthreadid.x + 1;
	r1.x = b[r1.x].w;
	r1.y = ((uint)r1.x >= (uint)r0.z) ? -1 : 0;
	if (r1.y != 0) {
		r1.x = -(r0.z) + r1.x;
		r1.y = r1.x * -12;
		r1.y = r0.w * r0.w + r1.y;
		r1.y = asint((float)(uint)r1.y);
		r1.y = asint(sqrt(asfloat(r1.y)));
		r1.y = asint(asfloat(r1.y) * 0.166666672 + 1);
		r0.z = (uint)asfloat(r1.y);
		r1.y = -(r0.z) + r0.w;
		r0.w = r1.y + -1;
		r1.y = r0.z + -1;
		r1.y = r0.w * r1.y;
		r1.y = r1.y * -3 + r1.x;
		r1.z = -(r0.z) + r0.w;
		r2 = r1.z * 3;
		r2 = ((uint)r1.y < (uint)r2.x) ? -1 : 0;
		if (r2.x != 0) {
			r1.x = (uint)r1.y / (uint)r1.z;
			r1.w = 1;
		} else {
			r1.xyw = r1.zzz;
		}
	} else {
		r1 = int4(0, 0, 0, 0);
	}
	r0 = r0.xzwy + r1;
	u[sv_dispatchthreadid.x] = r0;
}
