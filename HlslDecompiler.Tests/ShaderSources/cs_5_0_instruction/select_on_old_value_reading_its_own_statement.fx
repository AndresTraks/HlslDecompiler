cbuffer C : register(b0)
{
	int k;
	float4 f;
};

RWStructuredBuffer<int4> u : register(u0);

[numthreads(1, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int3 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	switch (k) {
		case 1:
		r0.x = 1;
		break;
		default:
		r0.x = 0;
		break;
	}
	r0.y = asint((float)(uint)sv_dispatchthreadid.x);
	r1 = asint(asfloat(r0.y) * f);
	r1 = asint(ceil(asfloat(r1)));
	r0.y = (k < 2) ? -1 : 0;
	r2 = (uint4)asfloat(r1);
	r2 = r2 & int4(1, 1, 1, 1);
	r2 = (r0.y != 0) ? r2 : r0.x;
	r0.x = (r0.x == 1) ? -1 : 0;
	r0.x = r0.y | r0.x;
	r3 = (asfloat(r1) == float4(1, 1, 1, 1)) ? -1 : 0;
	r0.yz = r3.zw & r3.xy;
	r0.y = r0.z & r0.y;
	r0.x = r0.y & r0.x;
	if (r0.x == 0) {
		r3 = (r2 == int4(1, 1, 1, 1)) ? -1 : 0;
		r3 = r3 & int4(1, 1, 1, 1);
		r1 = asint(asfloat(r1) * float4(0.5, 0.5, 0.5, 0.5));
		r1 = (int4)asfloat(r1);
		r1 = r1 + r3;
		u[sv_dispatchthreadid.x] = r1;
	}
	r0.y = sv_dispatchthreadid.x + 1;
	r1 = r0.x + r2;
	u[r0.y] = r1;
}
