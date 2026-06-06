using ASMP.Application.Auth;

using ASMP.Domain.Common;



namespace ASMP.Application.Common;



internal static class BranchResolver

{

    public static Result<long> Resolve(ICurrentUser user, long? requestedBranchId)

    {

        if (user.IsGlobalAdmin)

        {

            if (requestedBranchId.HasValue)

                return requestedBranchId.Value;

            if (user.BranchId.HasValue)

                return user.BranchId.Value;

            return Error.Validation("Branch.Required", "يجب تحديد الفرع أو تسجيل الدخول بفرع");

        }



        if (requestedBranchId.HasValue && user.BranchId.HasValue &&

            requestedBranchId.Value != user.BranchId.Value)

        {

            return Error.Forbidden(

                "Branch.Forbidden",

                "لا يمكن الوصول إلى بيانات فرع آخر. بدّل الفرع أولاً.");

        }



        if (user.BranchId.HasValue)

            return user.BranchId.Value;



        return Error.Validation("Branch.Required", "يجب تحديد الفرع أو تسجيل الدخول بفرع");

    }

}

