cbuffer C : register(b0)
{
	int divisor;
};

Buffer<int> inp;
RWBuffer<int> outp : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int2 r1;
	r0.x = inp.Load(sv_dispatchthreadid.x).x;
	r0.y = r0.x ^ divisor;
	r0.y = r0.y & -2147483648;
	r0.z = max(divisor, -(divisor));
	r0.w = max(r0.x, -(r0.x));
	r0.z = (uint)r0.w / (uint)r0.z;
	r1.x = -r0.z;
	r0.y = (r0.y != 0) ? r1.x : r0.z;
	r0.z = r0.x & -2147483648;
	r0.x = r0.x ^ 7;
	r0.x = r0.x & -2147483648;
	r1.x = r0.w & 15;
	r0.w = (uint)r0.w / 7;
	r1.y = -r1.x;
	r0.z = (r0.z != 0) ? r1.y : r1.x;
	r0.y = r0.z + r0.y;
	r0.z = -r0.w;
	r0.x = (r0.x != 0) ? r0.z : r0.w;
	r0.x = r0.x + r0.y;
	outp[sv_dispatchthreadid.x] = r0.x;
}
