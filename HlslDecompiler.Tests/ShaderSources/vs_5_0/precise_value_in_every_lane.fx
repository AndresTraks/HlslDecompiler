struct VS_OUT
{
	float4 sv_position : SV_Position;
	float4 a : A;
};

VS_OUT main(float4 a : A)
{
	VS_OUT o;

	precise float4 t0 = 2 * a;
	precise float4 t1 = a * a;
	precise float t2 = dot(t1, t0);
	precise float4 t3 = t2 * t2;
	o.sv_position = t3;
	o.a = t2;

	return o;
}
