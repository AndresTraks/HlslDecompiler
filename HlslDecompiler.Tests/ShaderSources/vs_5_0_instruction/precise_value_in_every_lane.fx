struct VS_OUT
{
	float4 sv_position : SV_Position;
	float4 a : A;
};

VS_OUT main(float4 a : A)
{
	precise VS_OUT o;

	precise float4 r0;
	precise float4 r1;
	r0 = a * float4(2, 2, 2, 2);
	r1 = a * a;
	r0.x = dot(r1, r0);
	o.sv_position = r0.x * r0.x;
	o.a = r0.x;

	return o;
}
