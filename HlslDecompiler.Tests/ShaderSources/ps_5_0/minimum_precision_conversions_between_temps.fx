struct PS_IN
{
	min16float4 a : A;
	float4 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	precise float4 t0 = 3 * ((float4)(i.a * i.a + (min16float4)i.b) + 1.5) + 2;
	return t0;
}
