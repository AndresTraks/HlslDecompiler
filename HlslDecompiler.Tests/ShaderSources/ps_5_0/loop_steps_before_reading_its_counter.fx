Buffer<uint> starts;
Buffer<float> values;

float main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	uint t0 = starts.Load((uint)sv_position.x).x;
	float t1 = 0;
	while (t0 != 0) {
		t0 = t0 >> 1;
		t1 = t1 + values.Load(t0).x;
	}
	return t1;
}
