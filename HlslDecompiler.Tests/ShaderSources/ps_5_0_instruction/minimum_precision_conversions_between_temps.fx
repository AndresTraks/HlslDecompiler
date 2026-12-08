struct PS_IN
{
	min16float4 a : A;
	float4 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	precise float4 o;

	precise float4 r0;
	r0 = i.a * i.a + (min16float4)(i.b);
	r0 = r0 + float4(1.5, 1.5, 1.5, 1.5);
	r0 = r0 * float4(3, 3, 3, 3);
	o = r0 + float4(2, 2, 2, 2);

	return o;
}
