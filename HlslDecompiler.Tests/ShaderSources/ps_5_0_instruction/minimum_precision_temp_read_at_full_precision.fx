struct PS_IN
{
	min16float4 a : A;
	float4 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	precise float4 o;

	min16float4 r0;
	r0 = i.a * i.a + i.a;
	o = (float4)(r0) + i.b;

	return o;
}
