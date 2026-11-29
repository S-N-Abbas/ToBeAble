using System.ComponentModel.DataAnnotations;

namespace TwoBAble.Core.Students;

public enum ProgressDomain
{
    Communication,
    [Display(Name = "Social Interaction")] SocialInteraction,
    [Display(Name = "Self-Care and Daily Living")] SelfCareAndDailyLiving,
    [Display(Name = "Motor Skills")] MotorSkills,
    [Display(Name = "Cognition and Learning")] CognitionAndLearning,
    [Display(Name = "Behaviour and Regulation")] BehaviourAndRegulation,
    Independence,
    Other
}

public enum ProgressOutcome
{
    [Display(Name = "Just Introduced")] JustIntroduced,
    Emerging,
    Progressing,
    [Display(Name = "Consistent with Support")] ConsistentWithSupport,
    [Display(Name = "Goal Achieved")] GoalAchieved,
    [Display(Name = "Review Needed")] ReviewNeeded
}