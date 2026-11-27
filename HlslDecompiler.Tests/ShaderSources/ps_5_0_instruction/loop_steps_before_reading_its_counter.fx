Buffer<uint> starts;
Buffer<float> values;

float main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float o;

	int4 r0;
	r0.x = (uint)sv_position.x;
	r0.x = starts.Load(r0.x).x;
	r0.y = r0.x;
	r0.z = 0;
	while (true) {
		if (r0.y == 0) break;
		r0.y = (uint)r0.y >> 1;
		r0.w = asint(values.Load(r0.y).x);
		r0.z = asint(asfloat(r0.w) + asfloat(r0.z));
	}
	o = asfloat(r0.z);

	return o;
}
