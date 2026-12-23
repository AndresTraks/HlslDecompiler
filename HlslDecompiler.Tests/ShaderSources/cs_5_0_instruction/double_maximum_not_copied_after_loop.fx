cbuffer C : register(b0)
{
	uint count : packoffset(c0);
	double threshold : packoffset(c0.z);
};

StructuredBuffer<float> vals : register(t0);
RWStructuredBuffer<double> acc : register(u0);

[numthreads(1, 1, 1)]
void main()
{
	float4 r0;
	double2 d0;
	int4 r1;
	double d1;
	double2 d2;
	double2 d3;
	d0 = 0;
	d1 = -1.#INF;
	r1.z = 0;
	while (true) {
		r1.w = ((uint)r1.z >= count) ? -1 : 0;
		if (r1.w != 0) break;
		r1.w = asint(vals[r1.z]);
		d2.x = (double)asfloat(r1.w);
		d2.y = -(d0.y) + d2.x;
		d3.x = d0.x + d2.y;
		d3.y = -(d0.x) + d3.x;
		d0.y = -(d2.y) + d3.y;
		d1 = max(d1, d2.x);
		r1.z = r1.z + 1;
		d0.x = d3.x;
	}
	d0.y = d1;
	d1 = d0.x;
	acc[0] = d1;
	d1 = d0.y;
	acc[1] = d1;
	r1.x = asint((threshold < d0.x) ? -1 : 0);
	r1.x = r1.x & 1065353216;
	d1 = (double)asfloat(r1.x);
	acc[2] = d1;
	d0.x = d0.x * 0.5;
	r0.x = (int)d0.x;
	d0.x = (double)r0.x;
	acc[3] = d0.x;
	r0.x = (uint)abs(d0.y);
	d0.x = (double)r0.x;
	acc[4] = d0.x;
}
